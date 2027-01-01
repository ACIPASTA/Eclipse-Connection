using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace EclipseConnection
{
    internal static class Epoch
    {
        static readonly DateTime Zero = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        public static long Seconds(DateTime utc)
        {
            return (long)Math.Floor((utc - Zero).TotalSeconds);
        }

        public static DateTime From(long seconds)
        {
            return Zero.AddSeconds(seconds);
        }

        public static long Minute(DateTime utc)
        {
            return (long)Math.Floor((utc - Zero).TotalMinutes);
        }
    }

    internal sealed class NetEvent
    {
        public const string Lost = "lost";
        public const string Back = "back";
        public const string Paused = "paused";
        public const string Latency = "latency";
        public const string Loss = "loss";
        public const string Dns = "dns";
        public const string DnsSlow = "dnsslow";
        public const string Target = "target";
        public const string TargetSlow = "targetslow";
        public const string Unstable = "unstable";
        public const string End = ".end";

        public DateTime Time;
        public string Kind = "";
        public string[] Args = new string[0];

        public NetEvent()
        {
        }

        public NetEvent(DateTime time, string kind, params string[] args)
        {
            Time = time;
            Kind = kind;
            Args = args;
        }

        public string Arg(int i)
        {
            return i >= 0 && i < Args.Length ? Args[i] : "";
        }

        public double Number(int i)
        {
            double v;
            return double.TryParse(Arg(i), NumberStyles.Float, CultureInfo.InvariantCulture, out v) && !double.IsNaN(v) && !double.IsInfinity(v) ? v : 0;
        }

        static string Clean(string v)
        {
            return (v ?? "").Replace(';', ' ').Replace('\r', ' ').Replace('\n', ' ');
        }

        public string Pack()
        {
            StringBuilder sb = new StringBuilder("E;");
            sb.Append(Epoch.Seconds(Time).ToString(CultureInfo.InvariantCulture)).Append(';').Append(Clean(Kind));
            foreach (string a in Args) sb.Append(';').Append(Clean(a));
            return sb.ToString();
        }

        public static NetEvent Unpack(string[] p)
        {
            long at;
            if (p.Length < 3 || p[2].Length == 0 || !long.TryParse(p[1], NumberStyles.None, CultureInfo.InvariantCulture, out at) || at > HistoryStore.LastSecond) return null;
            NetEvent e = new NetEvent();
            e.Time = Epoch.From(at);
            e.Kind = p[2];
            e.Args = new string[p.Length - 3];
            Array.Copy(p, 3, e.Args, 0, e.Args.Length);
            return e;
        }
    }

    internal struct TargetMinute
    {
        public string Id;
        public double Avg;
        public int Sent;
        public int Lost;
    }

    internal sealed class MinuteRecord
    {
        const int Fields = 15;
        const int MaxTargets = 16;

        public DateTime Time;
        public string Net = "";
        public double Avg = -1;
        public int Min = -1;
        public int Max = -1;
        public double Jitter;
        public int Sent;
        public int Lost;
        public int Dns = -1;
        public int DnsFails;
        public int Cuts;
        public int Offline;
        public int Score;
        public TargetMinute[] Targets = new TargetMinute[0];

        static string N(double v)
        {
            return v.ToString("0.#", CultureInfo.InvariantCulture);
        }

        static string I(int v)
        {
            return v.ToString(CultureInfo.InvariantCulture);
        }

        public string Pack()
        {
            StringBuilder sb = new StringBuilder();
            foreach (TargetMinute t in Targets)
            {
                if (sb.Length > 0) sb.Append(' ');
                sb.Append(t.Id).Append(',').Append(N(t.Avg)).Append(',').Append(I(t.Sent)).Append(',').Append(I(t.Lost));
            }
            return string.Join(";", new string[]
            {
                "M", Epoch.Minute(Time).ToString(CultureInfo.InvariantCulture), Net, N(Avg), I(Min), I(Max), N(Jitter), I(Sent), I(Lost),
                I(Dns), I(DnsFails), I(Cuts), I(Offline), I(Score), sb.ToString()
            });
        }

        static bool Real(string v, double low, double high, out double r)
        {
            return double.TryParse(v, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out r) && r >= low && r <= high;
        }

        static bool Whole(string v, int low, int high, out int r)
        {
            return int.TryParse(v, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out r) && r >= low && r <= high;
        }

        public static MinuteRecord Unpack(string[] p)
        {
            const int top = 600000;
            long at;
            if (p.Length != Fields || !long.TryParse(p[1], NumberStyles.None, CultureInfo.InvariantCulture, out at) || at > HistoryStore.LastSecond / 60) return null;
            MinuteRecord m = new MinuteRecord();
            m.Time = Epoch.From(at * 60);
            m.Net = p[2];
            if (!Real(p[3], -1, top, out m.Avg) || !Whole(p[4], -1, top, out m.Min) || !Whole(p[5], -1, top, out m.Max) || !Real(p[6], 0, top, out m.Jitter)) return null;
            if (!Whole(p[7], 0, top, out m.Sent) || !Whole(p[8], 0, m.Sent, out m.Lost) || !Whole(p[9], -1, top, out m.Dns) || !Whole(p[10], 0, top, out m.DnsFails)) return null;
            if (!Whole(p[11], 0, 60, out m.Cuts) || !Whole(p[12], 0, 60, out m.Offline) || !Whole(p[13], 0, 100, out m.Score)) return null;
            List<TargetMinute> list = new List<TargetMinute>();
            foreach (string item in p[14].Split(' '))
            {
                string[] q = item.Split(',');
                TargetMinute t = new TargetMinute();
                if (q.Length != 4 || q[0].Length == 0 || list.Count == MaxTargets) continue;
                if (!Real(q[1], -1, top, out t.Avg) || !Whole(q[2], 0, top, out t.Sent) || !Whole(q[3], 0, t.Sent, out t.Lost)) continue;
                t.Id = q[0];
                list.Add(t);
            }
            m.Targets = list.ToArray();
            return m;
        }
    }

    internal sealed class HistorySlice
    {
        public readonly List<MinuteRecord> Minutes = new List<MinuteRecord>();
        public readonly List<NetEvent> Events = new List<NetEvent>();
        public int Skipped;
    }

    internal sealed class HistoryStore : IDisposable
    {
        public const long LastSecond = 32503680000;
        const string NamePattern = "yyyy-MM-dd";
        const string Extension = ".log";
        const string LockName = "recording.lock";
        const long MaxFile = 16 * 1024 * 1024;

        readonly object gate = new object();
        readonly string folder;
        readonly Action prepare;
        FileStream owner;
        bool failed;

        public HistoryStore(string folder, Action prepare)
        {
            this.folder = folder;
            this.prepare = prepare;
        }

        public static HistoryStore Default()
        {
            return new HistoryStore(Paths.History, Paths.EnsureData);
        }

        void Ready()
        {
            if (prepare != null) prepare();
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
        }

        public bool Own()
        {
            lock (gate)
            {
                if (owner != null) return true;
                try
                {
                    Ready();
                    owner = new FileStream(Path.Combine(folder, LockName), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
                    return true;
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }

        public void Release()
        {
            lock (gate)
            {
                if (owner == null) return;
                owner.Dispose();
                owner = null;
            }
        }

        public void Dispose()
        {
            Release();
        }

        string FileFor(DateTime utcDay)
        {
            return Path.Combine(folder, utcDay.ToString(NamePattern, CultureInfo.InvariantCulture) + Extension);
        }

        static DateTime DayOf(string file)
        {
            DateTime day;
            return DateTime.TryParseExact(Path.GetFileNameWithoutExtension(file), NamePattern, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out day) ? day : DateTime.MinValue;
        }

        List<string> Files()
        {
            List<string> list = new List<string>();
            if (!Directory.Exists(folder)) return list;
            foreach (string file in Directory.GetFiles(folder, "*" + Extension))
            {
                if (DayOf(file) != DateTime.MinValue) list.Add(file);
            }
            return list;
        }

        public bool Add(MinuteRecord m)
        {
            return Append(m.Time, m.Pack());
        }

        public bool Add(NetEvent e)
        {
            return Append(e.Time, e.Pack());
        }

        bool Append(DateTime utc, string line)
        {
            lock (gate)
            {
                try
                {
                    Ready();
                    using (FileStream fs = new FileStream(FileFor(utc), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.ReadWrite | FileShare.Delete))
                    {
                        bool torn = false;
                        if (fs.Length > 0)
                        {
                            fs.Seek(-1, SeekOrigin.End);
                            torn = fs.ReadByte() != '\n';
                        }
                        fs.Seek(0, SeekOrigin.End);
                        byte[] data = Encoding.UTF8.GetBytes((torn ? "\n" : "") + line + "\n");
                        fs.Write(data, 0, data.Length);
                    }
                    failed = false;
                    return true;
                }
                catch (Exception ex)
                {
                    if (!failed) Log.Write(Lang.F("log.history", ex.Message));
                    failed = true;
                    return false;
                }
            }
        }

        public HistorySlice Read(DateTime fromUtc, DateTime toUtc)
        {
            HistorySlice slice = new HistorySlice();
            List<string> files;
            try
            {
                files = Files();
            }
            catch (Exception)
            {
                return slice;
            }
            files.Sort(StringComparer.Ordinal);
            foreach (string file in files)
            {
                DateTime day = DayOf(file);
                if (day < fromUtc.Date || day > toUtc.Date) continue;
                try
                {
                    Load(file, fromUtc, toUtc, slice);
                }
                catch (Exception)
                {
                    slice.Skipped++;
                }
            }
            slice.Minutes.Sort(delegate(MinuteRecord x, MinuteRecord y) { return x.Time.CompareTo(y.Time); });
            slice.Events.Sort(delegate(NetEvent x, NetEvent y) { return x.Time.CompareTo(y.Time); });
            Merge(slice.Minutes);
            return slice;
        }

        static void Load(string file, DateTime from, DateTime to, HistorySlice slice)
        {
            using (FileStream fs = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 65536, FileOptions.SequentialScan))
            {
                if (fs.Length > MaxFile)
                {
                    slice.Skipped++;
                    return;
                }
                using (StreamReader reader = new StreamReader(fs, Encoding.UTF8))
                {
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        if (line.Length == 0) continue;
                        string[] p = line.Split(';');
                        if (p[0] == "M")
                        {
                            MinuteRecord m = MinuteRecord.Unpack(p);
                            if (m == null) slice.Skipped++;
                            else if (m.Time >= from && m.Time < to) slice.Minutes.Add(m);
                        }
                        else if (p[0] == "E")
                        {
                            NetEvent e = NetEvent.Unpack(p);
                            if (e == null) slice.Skipped++;
                            else if (e.Time >= from && e.Time < to) slice.Events.Add(e);
                        }
                        else
                        {
                            slice.Skipped++;
                        }
                    }
                }
            }
        }

        static void Merge(List<MinuteRecord> minutes)
        {
            int kept = 0;
            for (int i = 0; i < minutes.Count; i++)
            {
                if (kept > 0 && minutes[kept - 1].Time == minutes[i].Time)
                {
                    if (minutes[i].Sent + minutes[i].Offline >= minutes[kept - 1].Sent + minutes[kept - 1].Offline) minutes[kept - 1] = minutes[i];
                    continue;
                }
                minutes[kept++] = minutes[i];
            }
            minutes.RemoveRange(kept, minutes.Count - kept);
        }

        public void Trim(int days, DateTime nowUtc)
        {
            lock (gate)
            {
                try
                {
                    DateTime oldest = nowUtc.Date.AddDays(-days);
                    foreach (string file in Files())
                    {
                        if (DayOf(file) < oldest) File.Delete(file);
                    }
                }
                catch (Exception ex)
                {
                    Log.Write(Lang.F("log.history", ex.Message));
                }
            }
        }

        public void Clear()
        {
            lock (gate)
            {
                foreach (string file in Files()) File.Delete(file);
            }
        }

        public void Measure(out int days, out long bytes)
        {
            days = 0;
            bytes = 0;
            try
            {
                foreach (string file in Files())
                {
                    days++;
                    bytes += new FileInfo(file).Length;
                }
            }
            catch (Exception)
            {
            }
        }
    }

    internal sealed class HistoryBucket
    {
        public DateTime From;
        public DateTime To;
        public int Minutes;
        public int Replied;
        public double Avg = -1;
        public int Min = -1;
        public int Max = -1;
        public double Jitter;
        public double Dns = -1;
        public int Sent;
        public int Lost;
        public int Cuts;
        public long Offline;
        public double Score = -1;
        double avgSum;
        double jitterSum;
        double dnsSum;
        int dnsCount;
        double scoreSum;

        public double Loss
        {
            get { return Sent > 0 ? Lost * 100.0 / Sent : 0; }
        }

        public void Add(MinuteRecord m)
        {
            Minutes++;
            scoreSum += m.Score;
            Score = scoreSum / Minutes;
            Sent += m.Sent;
            Lost += m.Lost;
            Cuts += m.Cuts;
            Offline += m.Offline;
            if (m.Dns >= 0)
            {
                dnsSum += m.Dns;
                Dns = dnsSum / ++dnsCount;
            }
            if (m.Avg < 0) return;
            Replied++;
            avgSum += m.Avg;
            jitterSum += m.Jitter;
            Avg = avgSum / Replied;
            Jitter = jitterSum / Replied;
            if (Min < 0 || m.Min < Min) Min = m.Min;
            if (m.Max > Max) Max = m.Max;
        }
    }

    internal static class HistoryMath
    {
        public static HistoryBucket Total(IList<MinuteRecord> minutes, DateTime from, DateTime to)
        {
            HistoryBucket b = new HistoryBucket();
            b.From = from;
            b.To = to;
            foreach (MinuteRecord m in minutes) b.Add(m);
            return b;
        }

        static List<HistoryBucket> Fill(List<HistoryBucket> list, IList<MinuteRecord> minutes)
        {
            int at = 0;
            foreach (MinuteRecord m in minutes)
            {
                while (at < list.Count && m.Time >= list[at].To) at++;
                if (at == list.Count) break;
                if (m.Time >= list[at].From) list[at].Add(m);
            }
            return list;
        }

        static HistoryBucket Empty(DateTime from, DateTime to)
        {
            HistoryBucket b = new HistoryBucket();
            b.From = from;
            b.To = to;
            return b;
        }

        public static List<HistoryBucket> Split(IList<MinuteRecord> minutes, DateTime fromUtc, DateTime toUtc, int stepMinutes)
        {
            List<HistoryBucket> list = new List<HistoryBucket>();
            for (DateTime t = fromUtc; t < toUtc; t = t.AddMinutes(stepMinutes))
            {
                DateTime end = t.AddMinutes(stepMinutes);
                list.Add(Empty(t, end < toUtc ? end : toUtc));
            }
            return Fill(list, minutes);
        }

        public static List<HistoryBucket> Days(IList<MinuteRecord> minutes, DateTime firstLocal, DateTime lastLocal)
        {
            List<HistoryBucket> list = new List<HistoryBucket>();
            for (DateTime d = firstLocal.Date; d <= lastLocal.Date; d = d.AddDays(1)) list.Add(Empty(Utc(d), Utc(d.AddDays(1))));
            return Fill(list, minutes);
        }

        public static DateTime Utc(DateTime local)
        {
            return DateTime.SpecifyKind(local, DateTimeKind.Local).ToUniversalTime();
        }
    }

    internal sealed class Pattern
    {
        const int MinDays = 4;
        const int MinBadDays = 3;
        const int MinMinutes = 20;
        const int BadMinutes = 3;
        const int BadScore = 60;
        const double HotShare = 0.6;

        public int From;
        public int To;
        public int BadDays;
        public int Days;

        static bool Bad(MinuteRecord m)
        {
            return m.Offline > 5 || m.Score < BadScore;
        }

        public static Pattern Find(IEnumerable<MinuteRecord> minutes)
        {
            Dictionary<long, int[]> slots = new Dictionary<long, int[]>();
            foreach (MinuteRecord m in minutes)
            {
                DateTime local = m.Time.ToLocalTime();
                long key = (long)(local.Date - DateTime.MinValue).TotalDays * 24 + local.Hour;
                int[] s;
                if (!slots.TryGetValue(key, out s)) slots[key] = s = new int[2];
                s[0]++;
                if (Bad(m)) s[1]++;
            }
            int[] covered = new int[24];
            int[] bad = new int[24];
            int coveredAll = 0;
            int badAll = 0;
            foreach (KeyValuePair<long, int[]> s in slots)
            {
                if (s.Value[0] < MinMinutes) continue;
                int hour = (int)(s.Key % 24);
                covered[hour]++;
                coveredAll++;
                if (s.Value[1] < BadMinutes) continue;
                bad[hour]++;
                badAll++;
            }
            bool[] hot = new bool[24];
            int hotCount = 0;
            int hotBad = 0;
            int hotCovered = 0;
            int best = -1;
            for (int h = 0; h < 24; h++)
            {
                hot[h] = covered[h] >= MinDays && bad[h] >= MinBadDays && bad[h] >= covered[h] * HotShare;
                if (!hot[h]) continue;
                hotCount++;
                hotBad += bad[h];
                hotCovered += covered[h];
                if (best < 0 || bad[h] > bad[best]) best = h;
            }
            if (best < 0 || hotCount > 8) return null;
            int restCovered = coveredAll - hotCovered;
            if (restCovered < MinDays || (badAll - hotBad) / (double)restCovered > hotBad / (double)hotCovered / 2) return null;
            Pattern p = new Pattern();
            p.From = best;
            p.To = best;
            while (hot[(p.From + 23) % 24] && (p.From + 23) % 24 != best) p.From = (p.From + 23) % 24;
            while (hot[(p.To + 1) % 24] && (p.To + 1) % 24 != p.From) p.To = (p.To + 1) % 24;
            p.To = (p.To + 1) % 24;
            p.BadDays = bad[best];
            p.Days = covered[best];
            return p;
        }
    }
}
