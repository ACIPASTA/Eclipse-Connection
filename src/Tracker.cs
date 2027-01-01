using System;
using System.Collections.Generic;
using System.Globalization;

namespace EclipseConnection
{
    internal sealed class MonitorTarget
    {
        public const string Gateway = "gw";
        public const string Cloudflare = "cf";
        public const string Google = "gg";
        public const string External = "ext";
        public const string Own = "own";

        public readonly string Id;
        public volatile string Host;

        public MonitorTarget(string id, string host)
        {
            Id = id;
            Host = host;
        }

        public bool Line
        {
            get { return Id == Cloudflare || Id == Google; }
        }

        public bool Chosen
        {
            get { return Id == External || Id == Own; }
        }

        public string Name
        {
            get { return NameOf(Id); }
        }

        public static string NameOf(string id)
        {
            string key = "net.target." + id;
            return Lang.Has(key) ? Lang.T(key) : Lang.T("net.target.ext");
        }
    }

    internal sealed class Round
    {
        public DateTime Time;
        public int[] Ms = new int[0];
        public bool Link = true;
        public bool Extra;
        public int Dns = LatencyProbe.None;
        public string Net = "";
    }

    internal sealed class Baseline
    {
        const int MinMinutes = 60;

        public double Avg = -1;
        public double Jitter = -1;
        public double Loss;
        public double Dns = -1;

        static double Middle(List<double> list)
        {
            if (list.Count < MinMinutes) return -1;
            list.Sort();
            return list[list.Count / 2];
        }

        public static Baseline From(IEnumerable<MinuteRecord> minutes, string net)
        {
            List<double> avg = new List<double>();
            List<double> jitter = new List<double>();
            List<double> dns = new List<double>();
            long sent = 0;
            long lost = 0;
            foreach (MinuteRecord m in minutes)
            {
                if (m.Net != net) continue;
                sent += m.Sent;
                lost += m.Lost;
                if (m.Dns >= 0) dns.Add(m.Dns);
                if (m.Avg < 0) continue;
                avg.Add(m.Avg);
                jitter.Add(m.Jitter);
            }
            Baseline b = new Baseline();
            b.Avg = Middle(avg);
            b.Jitter = Middle(jitter);
            b.Dns = Middle(dns);
            b.Loss = b.Avg >= 0 && sent > 0 ? lost * 100.0 / sent : 0;
            return b;
        }
    }

    internal sealed class Condition
    {
        readonly int enter;
        readonly int leave;
        DateTime bad = DateTime.MinValue;
        DateTime good = DateTime.MinValue;

        public bool Active;
        public DateTime Start;
        public DateTime End;

        public Condition(int enterSeconds, int leaveSeconds)
        {
            enter = enterSeconds;
            leave = leaveSeconds;
        }

        public int Seconds
        {
            get { return (int)Math.Max(0, (End - Start).TotalSeconds); }
        }

        public bool Begins(bool wrong, DateTime now)
        {
            if (Active) return false;
            if (!wrong)
            {
                bad = DateTime.MinValue;
                return false;
            }
            if (bad == DateTime.MinValue) bad = now;
            if ((now - bad).TotalSeconds < enter) return false;
            Active = true;
            Start = bad;
            good = DateTime.MinValue;
            return true;
        }

        public bool Ends(bool clear, DateTime now)
        {
            if (!Active) return false;
            if (!clear)
            {
                good = DateTime.MinValue;
                return false;
            }
            if (good == DateTime.MinValue) good = now;
            if ((now - good).TotalSeconds < leave) return false;
            End = good;
            Close();
            return true;
        }

        public bool Cut(DateTime now)
        {
            bool was = Active;
            End = now;
            Close();
            return was;
        }

        void Close()
        {
            Active = false;
            bad = DateTime.MinValue;
            good = DateTime.MinValue;
        }
    }

    internal sealed class TargetView
    {
        public MonitorTarget Target;
        public int Last = LatencyProbe.None;
        public TargetStats Stats = new TargetStats();
        public bool Silent;
    }

    internal sealed class MonitorView
    {
        public bool On;
        public bool Recording = true;
        public bool Ready;
        public bool Down;
        public DateTime DownSince;
        public string Place = "";
        public double Minutes;
        public LineStats Line = new LineStats();
        public Quality Quality = new Quality();
        public int Score = -1;
        public int Cuts;
        public TargetView[] Targets = new TargetView[0];
        public int[] Samples = new int[0];
        public DateTime[] Times = new DateTime[0];
        public string Reference = "";
        public int Dns = LatencyProbe.None;
        public bool DnsFailing;
        public Baseline Usual = new Baseline();
        public Pattern Pattern;
        public readonly Dictionary<string, NetEvent> Active = new Dictionary<string, NetEvent>();
    }

    internal sealed class NetTracker
    {
        public const int WindowMinutes = 10;
        const int Confirm = 3;
        const int ShortSeconds = 120;
        const int ShortRounds = 8;
        const int MinRounds = 5;
        const int CutMinutes = 30;
        const int ManyCuts = 3;
        const int UsualMinutes = 20;
        const int UsualKeep = 720;

        sealed class Outage
        {
            public DateTime Start;
            public DateTime End = DateTime.MaxValue;
        }

        readonly object gate = new object();
        readonly MonitorTarget[] targets;
        readonly int interval;
        readonly Action<MinuteRecord> onMinute;
        readonly Action<NetEvent> onEvent;
        readonly List<Round> window = new List<Round>();
        readonly List<Round> pending = new List<Round>();
        readonly List<Round> minute = new List<Round>();
        readonly List<Outage> outages = new List<Outage>();
        readonly Dictionary<string, Condition> conditions = new Dictionary<string, Condition>();
        readonly Dictionary<string, NetEvent> active = new Dictionary<string, NetEvent>();
        readonly Dictionary<string, List<double>> usual = new Dictionary<string, List<double>>();
        readonly List<int> dns = new List<int>();
        readonly bool[] answered;
        readonly int[] before;
        readonly int gateway;
        DateTime minuteAt = DateTime.MinValue;
        DateTime last = DateTime.MinValue;
        Outage outage;
        string place = "";
        string net;
        int dnsFails;
        DateTime dnsFailed;
        Baseline learned = new Baseline();
        Pattern learnedPattern;
        string learnedFor;

        public NetTracker(MonitorTarget[] targets, int interval, Action<MinuteRecord> onMinute, Action<NetEvent> onEvent)
        {
            this.targets = targets;
            this.interval = interval;
            this.onMinute = onMinute;
            this.onEvent = onEvent;
            answered = new bool[targets.Length];
            before = new int[targets.Length];
            for (int i = 0; i < before.Length; i++) before[i] = LatencyProbe.Lost;
            gateway = Array.FindIndex(targets, delegate(MonitorTarget t) { return t.Id == MonitorTarget.Gateway; });
        }

        public bool Doubtful
        {
            get { lock (gate) return pending.Count > 0; }
        }

        public bool Down
        {
            get { lock (gate) return outage != null; }
        }

        int GapLimit
        {
            get { return Math.Max(60, interval * 4); }
        }

        int ShortSpan
        {
            get { return Math.Max(ShortSeconds, interval * ShortRounds); }
        }

        public void Learn(Baseline b, Pattern p, string network)
        {
            lock (gate)
            {
                learned = b;
                learnedPattern = p;
                learnedFor = network;
            }
        }

        Baseline Usual
        {
            get { return net != null && net == learnedFor ? learned : new Baseline(); }
        }

        static DateTime MinuteOf(DateTime t)
        {
            return new DateTime(t.Ticks - t.Ticks % TimeSpan.TicksPerMinute, DateTimeKind.Utc);
        }

        static string N(double v)
        {
            return Math.Round(v, 1).ToString("0.#", CultureInfo.InvariantCulture);
        }

        static string N(int v)
        {
            return v.ToString(CultureInfo.InvariantCulture);
        }

        bool Reached(Round r)
        {
            for (int i = 0; i < targets.Length; i++)
            {
                if ((targets[i].Line || targets[i].Id == MonitorTarget.External) && r.Ms[i] >= 0) return true;
            }
            return false;
        }

        public void Feed(Round r)
        {
            lock (gate)
            {
                if (last != DateTime.MinValue)
                {
                    double gap = (r.Time - last).TotalSeconds;
                    if (gap > GapLimit || gap < -2) Break(r.Time, gap);
                }
                if (net != null && r.Net != net) Moved(r.Time);
                net = r.Net;
                if (minuteAt == DateTime.MinValue) minuteAt = MinuteOf(r.Time);
                last = r.Time;
                for (int i = 0; i < targets.Length; i++)
                {
                    if (r.Ms[i] >= 0) answered[i] = true;
                }
                bool reached = Reached(r);
                if (outage != null)
                {
                    if (reached)
                    {
                        outage.End = r.Time;
                        Emit(new NetEvent(r.Time, NetEvent.Back, N((int)(outage.End - outage.Start).TotalSeconds)));
                        outage = null;
                    }
                    Roll(r.Time);
                    if (!reached) return;
                }
                else if (!reached)
                {
                    pending.Add(r);
                    if (pending.Count >= Confirm) Fall(r.Time);
                    return;
                }
                foreach (Round p in pending) Commit(p);
                pending.Clear();
                Commit(r);
                if (!r.Extra) Judge(r);
            }
        }

        public void Flush()
        {
            lock (gate)
            {
                pending.Clear();
                if (last == DateTime.MinValue) return;
                CutAll(last);
                if (outage != null)
                {
                    outage.End = last;
                    outage = null;
                }
                CloseMinute();
                Forget();
            }
        }

        void Forget()
        {
            window.Clear();
            pending.Clear();
            minute.Clear();
            outages.Clear();
            dns.Clear();
            dnsFails = 0;
            minuteAt = DateTime.MinValue;
            last = DateTime.MinValue;
            for (int i = 0; i < before.Length; i++) before[i] = LatencyProbe.Lost;
        }

        void Break(DateTime now, double gap)
        {
            DateTime at = last;
            Flush();
            if (gap > 0) Emit(new NetEvent(at, NetEvent.Paused, N((int)Math.Min(gap, int.MaxValue))));
            usual.Clear();
        }

        void Moved(DateTime now)
        {
            CutAll(now);
            if (minuteAt != DateTime.MinValue) Roll(now);
            CloseMinute();
            window.Clear();
            minute.Clear();
            dns.Clear();
            dnsFails = 0;
            usual.Clear();
            for (int i = 0; i < answered.Length; i++) answered[i] = false;
        }

        void Fall(DateTime now)
        {
            outage = new Outage();
            outage.Start = pending[0].Time;
            outages.Add(outage);
            place = OutagePlace();
            pending.Clear();
            CutAll(outage.Start);
            Emit(new NetEvent(outage.Start, NetEvent.Lost, place));
            Roll(now);
        }

        string OutagePlace()
        {
            bool link = true;
            bool near = false;
            foreach (Round p in pending)
            {
                if (!p.Link) link = false;
                if (gateway >= 0 && p.Ms[gateway] >= 0) near = true;
            }
            if (!link) return "link";
            if (near) return "outside";
            return gateway >= 0 && answered[gateway] ? "local" : "";
        }

        double Offline(DateTime from, DateTime to)
        {
            double sum = 0;
            foreach (Outage o in outages)
            {
                DateTime a = o.Start > from ? o.Start : from;
                DateTime b = o.End < to ? o.End : to;
                if (b > a) sum += (b - a).TotalSeconds;
            }
            return sum;
        }

        int CutsIn(DateTime from, DateTime to)
        {
            int n = 0;
            foreach (Outage o in outages)
            {
                if (o.Start >= from && o.Start < to) n++;
            }
            return n;
        }

        void Roll(DateTime now)
        {
            DateTime next = MinuteOf(now);
            while (minuteAt < next)
            {
                CloseMinute();
                minuteAt = minuteAt.AddMinutes(1);
            }
            DateTime old = now.AddMinutes(-CutMinutes);
            outages.RemoveAll(delegate(Outage o) { return o.End < old; });
        }

        void Commit(Round r)
        {
            if (MinuteOf(r.Time) > minuteAt) Roll(r.Time);
            if (r.Extra) return;
            minute.Add(r);
            window.Add(r);
            DateTime old = r.Time.AddMinutes(-WindowMinutes);
            window.RemoveAll(delegate(Round x) { return x.Time < old; });
        }

        TargetStats[] Measure(List<Round> rounds, int[] start)
        {
            TargetStats[] stats = new TargetStats[targets.Length];
            int[] samples = new int[rounds.Count];
            for (int i = 0; i < targets.Length; i++)
            {
                for (int k = 0; k < samples.Length; k++) samples[k] = rounds[k].Ms[i];
                stats[i] = TargetStats.From(samples, start == null ? LatencyProbe.Lost : start[i]);
            }
            return stats;
        }

        LineStats LineOf(TargetStats[] stats)
        {
            bool[] line = new bool[targets.Length];
            bool any = false;
            for (int i = 0; i < targets.Length; i++)
            {
                line[i] = targets[i].Line;
                if (line[i] && stats[i].Replies > 0) any = true;
            }
            for (int i = 0; !any && i < targets.Length; i++) line[i] = targets[i].Id == MonitorTarget.External && stats[i].Replies > 0;
            return LineStats.From(stats, line);
        }

        void CloseMinute()
        {
            DateTime end = minuteAt.AddMinutes(1);
            double offline = minuteAt == DateTime.MinValue ? 0 : Offline(minuteAt, last < end ? last : end);
            if (minute.Count == 0 && offline < 1)
            {
                minute.Clear();
                return;
            }
            TargetStats[] stats = Measure(minute, before);
            LineStats line = LineOf(stats);
            MinuteRecord m = new MinuteRecord();
            m.Time = minuteAt;
            m.Net = net ?? "";
            m.Avg = line.Avg;
            m.Min = line.Min;
            m.Max = line.Max;
            m.Jitter = line.Jitter;
            m.Sent = line.Sent;
            m.Lost = line.Lost;
            m.Cuts = Math.Min(60, CutsIn(minuteAt, end));
            m.Offline = (int)Math.Max(0, Math.Min(60, Math.Round(offline)));
            long sum = 0;
            int count = 0;
            foreach (Round r in minute)
            {
                if (r.Dns >= 0)
                {
                    sum += r.Dns;
                    count++;
                }
                else if (r.Dns == LatencyProbe.Lost)
                {
                    m.DnsFails++;
                }
            }
            if (count > 0) m.Dns = (int)(sum / count);
            m.Score = Quality.Of(line.Avg, line.Jitter, line.Loss, line.Unsteady, m.Cuts, m.Offline / 60.0).Score;
            List<TargetMinute> list = new List<TargetMinute>();
            for (int i = 0; i < targets.Length; i++)
            {
                if (stats[i].Sent == 0) continue;
                TargetMinute t = new TargetMinute();
                t.Id = targets[i].Id;
                t.Avg = stats[i].Avg;
                t.Sent = stats[i].Sent;
                t.Lost = stats[i].Lost;
                list.Add(t);
                if (targets[i].Chosen && stats[i].Avg >= 0) Remember(t.Id, stats[i].Avg);
            }
            m.Targets = list.ToArray();
            for (int i = 0; i < targets.Length; i++)
            {
                for (int k = minute.Count - 1; k >= 0; k--)
                {
                    if (minute[k].Ms[i] < 0) continue;
                    before[i] = minute[k].Ms[i];
                    break;
                }
            }
            minute.Clear();
            onMinute(m);
        }

        void Remember(string id, double avg)
        {
            List<double> list;
            if (!usual.TryGetValue(id, out list)) usual[id] = list = new List<double>();
            list.Add(avg);
            if (list.Count > UsualKeep) list.RemoveAt(0);
        }

        double UsualOf(string id)
        {
            List<double> list;
            if (!usual.TryGetValue(id, out list) || list.Count < UsualMinutes) return -1;
            List<double> sorted = new List<double>(list);
            sorted.Sort();
            return sorted[sorted.Count / 2];
        }

        void Emit(NetEvent e)
        {
            onEvent(e);
        }

        Condition Of(string key, int enter, int leave)
        {
            Condition c;
            if (!conditions.TryGetValue(key, out c)) conditions[key] = c = new Condition(enter, leave);
            return c;
        }

        void Step(string kind, string id, bool wrong, bool clear, DateTime now, params string[] args)
        {
            string key = id.Length > 0 ? kind + " " + id : kind;
            Condition c = Of(key, 30, 60);
            if (c.Begins(wrong, now))
            {
                NetEvent e = new NetEvent(c.Start, kind, args);
                active[key] = e;
                Emit(e);
            }
            else if (c.Active && wrong)
            {
                active[key] = new NetEvent(c.Start, kind, args);
            }
            if (c.Ends(clear, now)) Finish(key, c);
        }

        void Finish(string key, Condition c)
        {
            active.Remove(key);
            string[] p = key.Split(' ');
            if (p.Length > 1) Emit(new NetEvent(c.End, p[0] + NetEvent.End, p[1], N(c.Seconds)));
            else Emit(new NetEvent(c.End, p[0] + NetEvent.End, N(c.Seconds)));
        }

        void CutAll(DateTime now)
        {
            foreach (KeyValuePair<string, Condition> c in conditions)
            {
                if (c.Value.Cut(now)) Finish(c.Key, c.Value);
            }
        }

        string PlaceOf(TargetStats[] stats, double share, bool loss)
        {
            if (gateway < 0 || !answered[gateway] || stats[gateway].Sent == 0) return "";
            TargetStats g = stats[gateway];
            if (loss) return g.Lost >= 2 && g.Loss >= share / 2 ? "local" : "outside";
            return g.Mid >= 20 && g.Mid >= share / 2 ? "local" : "outside";
        }

        void Judge(Round r)
        {
            DateTime now = r.Time;
            DateTime from = now.AddSeconds(-ShortSpan);
            List<Round> recent = window.FindAll(delegate(Round x) { return x.Time > from; });
            JudgeDns(r);
            if (recent.Count < MinRounds) return;
            TargetStats[] stats = Measure(recent, null);
            LineStats line = LineOf(stats);
            Baseline baseline = Usual;
            double limit = baseline.Avg >= 0 ? Math.Max(baseline.Avg * 1.6, baseline.Avg + 25) : 150;
            string normal = baseline.Avg >= 0 ? N((int)Math.Round(baseline.Avg)) : "";
            double extra = line.Mid - Math.Max(0, baseline.Avg);
            bool slow = line.Mid > limit;
            Step(NetEvent.Latency, "", slow, line.Mid >= 0 && line.Mid < limit * 0.85, now, N((int)Math.Round(line.Mid)), normal, PlaceOf(stats, extra, false));
            double lossLimit = Math.Max(5, baseline.Loss + 4);
            Step(NetEvent.Loss, "", line.Lost >= 3 && line.Loss >= lossLimit, line.Loss < lossLimit / 2, now, N(line.Loss), PlaceOf(stats, line.Loss, true));
            double jitterLimit = Math.Max(20, baseline.Jitter * 3);
            int cuts = CutsIn(now.AddMinutes(-CutMinutes), now);
            bool shaky = line.Jitter > jitterLimit && line.Unsteady >= 20;
            Step(NetEvent.Unstable, "", shaky || cuts >= ManyCuts, cuts < ManyCuts && (line.Jitter < jitterLimit * 0.7 || line.Unsteady < 10), now, N((int)Math.Round(line.Jitter)), N(cuts));
            bool lineSlow = active.ContainsKey(NetEvent.Latency) || slow;
            for (int i = 0; i < targets.Length; i++)
            {
                if (!targets[i].Chosen) continue;
                TargetStats t = stats[i];
                string id = targets[i].Id;
                Step(NetEvent.Target, id, answered[i] && t.Sent >= MinRounds && t.Replies == 0, t.Loss < 50 && t.Replies > 0, now, id);
                double own = UsualOf(id);
                double ownLimit = Math.Max(own * 1.6, own + 30);
                Step(NetEvent.TargetSlow, id, own >= 0 && !lineSlow && t.Mid > ownLimit, own < 0 || (t.Mid >= 0 && t.Mid < ownLimit * 0.85), now,
                    id, N((int)Math.Round(Math.Max(0, t.Mid))), N((int)Math.Round(Math.Max(0, own))));
            }
        }

        void JudgeDns(Round r)
        {
            if (r.Dns == LatencyProbe.None) return;
            Condition c = Of(NetEvent.Dns, 1, 0);
            if (r.Dns < 0)
            {
                if (dnsFails++ == 0) dnsFailed = r.Time;
                if (dnsFails >= 2 && !c.Active)
                {
                    c.Begins(true, dnsFailed);
                    c.Begins(true, r.Time);
                    NetEvent e = new NetEvent(dnsFailed, NetEvent.Dns);
                    active[NetEvent.Dns] = e;
                    Emit(e);
                }
                return;
            }
            dnsFails = 0;
            if (c.Ends(true, r.Time)) Finish(NetEvent.Dns, c);
            dns.Add(r.Dns);
            if (dns.Count > 5) dns.RemoveAt(0);
            if (dns.Count < 3) return;
            List<int> sorted = new List<int>(dns);
            sorted.Sort();
            int middle = sorted[sorted.Count / 2];
            Baseline baseline = Usual;
            double limit = baseline.Dns >= 0 ? Math.Max(80, baseline.Dns * 3) : 200;
            Step(NetEvent.DnsSlow, "", middle > limit, middle < limit * 0.8, r.Time, N(middle), baseline.Dns >= 0 ? N((int)Math.Round(baseline.Dns)) : "");
        }

        public MonitorView View()
        {
            lock (gate)
            {
                MonitorView v = new MonitorView();
                v.On = true;
                v.Down = outage != null;
                if (v.Down)
                {
                    v.DownSince = outage.Start;
                    v.Place = place;
                }
                TargetStats[] stats = Measure(window, null);
                v.Line = LineOf(stats);
                v.Ready = window.Count >= 3 || v.Down;
                DateTime now = last;
                if (window.Count > 0) v.Minutes = Math.Max(interval / 60.0, (now - window[0].Time).TotalMinutes);
                DateTime from = now == DateTime.MinValue ? now : now.AddMinutes(-WindowMinutes);
                v.Cuts = CutsIn(from, DateTime.MaxValue);
                double offline = now == DateTime.MinValue ? 0 : Offline(from, now) / (WindowMinutes * 60.0);
                if (v.Ready)
                {
                    v.Quality = Quality.Of(v.Line.Avg, v.Line.Jitter, v.Line.Loss, v.Line.Unsteady, v.Cuts, v.Down ? 1 : offline);
                    v.Score = v.Quality.Score;
                }
                int reference = v.Line.Reference;
                if (reference >= 0) v.Reference = targets[reference].Id;
                v.Samples = new int[window.Count];
                v.Times = new DateTime[window.Count];
                for (int i = 0; i < window.Count; i++)
                {
                    v.Samples[i] = reference >= 0 ? window[i].Ms[reference] : LatencyProbe.Lost;
                    v.Times[i] = window[i].Time;
                    if (window[i].Dns != LatencyProbe.None) v.Dns = window[i].Dns;
                }
                v.DnsFailing = active.ContainsKey(NetEvent.Dns);
                v.Targets = new TargetView[targets.Length];
                for (int i = 0; i < targets.Length; i++)
                {
                    TargetView t = new TargetView();
                    t.Target = targets[i];
                    t.Stats = stats[i];
                    t.Silent = !answered[i];
                    if (window.Count > 0) t.Last = window[window.Count - 1].Ms[i];
                    if (v.Down) t.Last = LatencyProbe.Lost;
                    v.Targets[i] = t;
                }
                v.Usual = Usual;
                v.Pattern = net == learnedFor ? learnedPattern : null;
                foreach (KeyValuePair<string, NetEvent> e in active) v.Active[e.Key] = e.Value;
                return v;
            }
        }
    }
}
