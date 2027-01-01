using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace EclipseConnection
{
    internal static class HostText
    {
        const int MaxLength = 253;

        static bool Usable(IPAddress ip)
        {
            if (ip.Equals(IPAddress.Any) || ip.Equals(IPAddress.Broadcast) || ip.Equals(IPAddress.IPv6Any) || ip.IsIPv6Multicast) return false;
            byte[] b = ip.GetAddressBytes();
            return b.Length != 4 || (b[0] != 0 && b[0] < 224);
        }

        public static bool Clean(string value, out string host)
        {
            string s = (value ?? "").Trim();
            host = "";
            if (s.Length == 0) return true;
            int scheme = s.IndexOf("://", StringComparison.Ordinal);
            if (scheme >= 0) s = s.Substring(scheme + 3);
            int cut = s.IndexOfAny(new char[] { '/', '?', '#' });
            if (cut >= 0) s = s.Substring(0, cut);
            IPAddress ip;
            if (s.IndexOf(':') != s.LastIndexOf(':'))
            {
                if (!IPAddress.TryParse(s, out ip) || ip.AddressFamily != AddressFamily.InterNetworkV6 || !Usable(ip)) return false;
                ip.ScopeId = 0;
                host = ip.ToString();
                return true;
            }
            int port = s.IndexOf(':');
            if (port >= 0) s = s.Substring(0, port);
            s = s.Trim().TrimEnd('.').ToLowerInvariant();
            if (s.Length == 0) return false;
            try
            {
                s = new IdnMapping().GetAscii(s);
            }
            catch (ArgumentException)
            {
                return false;
            }
            if (s.Length > MaxLength) return false;
            UriHostNameType type = Uri.CheckHostName(s);
            if (type == UriHostNameType.IPv4)
            {
                if (s.Split('.').Length != 4 || !IPAddress.TryParse(s, out ip) || !Usable(ip)) return false;
                host = ip.ToString();
                return true;
            }
            bool digits = true;
            foreach (char c in s)
            {
                if (c != '.' && (c < '0' || c > '9')) digits = false;
            }
            if (type != UriHostNameType.Dns || digits) return false;
            host = s;
            return true;
        }
    }

    internal sealed class MonitorSettings
    {
        public const int DefaultSeconds = 10;
        public const int DefaultDays = 90;
        public static readonly int[] SecondChoices = { 5, 10, 30, 60 };
        public static readonly int[] DayChoices = { 7, 30, 90, 180 };

        public bool On;
        public int Seconds = DefaultSeconds;
        public int Days = DefaultDays;
        public string External = "";
        public string Own = "";
        public string Dns = "";
        public bool ExternalListed;
        public bool OwnListed;

        public static int Pick(int value, int[] choices, int fallback)
        {
            return Array.IndexOf(choices, value) >= 0 ? value : fallback;
        }

        public static MonitorSettings From(AppConfig cfg)
        {
            MonitorSettings s = new MonitorSettings();
            s.On = cfg.Monitor;
            s.Seconds = cfg.MonitorSeconds;
            s.Days = cfg.HistoryDays;
            s.External = cfg.MonitorHost;
            s.Own = cfg.MonitorOwn;
            s.Dns = cfg.Dns;
            Targets listed = new Targets(cfg.Targets);
            s.ExternalListed = listed.MatchDomain(s.External);
            s.OwnListed = listed.MatchDomain(s.Own);
            return s;
        }

        public bool Same(MonitorSettings o)
        {
            return o != null && On == o.On && Seconds == o.Seconds && Days == o.Days && External == o.External && Own == o.Own
                && Dns == o.Dns && ExternalListed == o.ExternalListed && OwnListed == o.OwnListed;
        }
    }

    internal sealed class NetMonitor : IDisposable
    {
        const string DnsName = "www.msftconnecttest.com";
        const int DnsTimeout = 2000;
        const int DnsSeconds = 60;
        const int DoubtMs = 1500;
        const int DownMs = 5000;
        const int RestMs = 500;
        const int SettleSeconds = 15;
        const int LearnHours = 6;
        const int UsualDays = 7;
        const int PatternDays = 14;
        const int StopWait = 2000;

        readonly object gate = new object();
        readonly HistoryStore store;
        readonly Func<MonitorTarget, EchoTarget, string, Task<int>> ask;
        MonitorSettings current = new MonitorSettings();
        CancellationTokenSource stop;
        Task loop = Task.FromResult(0);
        NetTracker tracker;
        volatile bool recording;
        bool disposed;

        public event Action Updated;

        public NetMonitor(HistoryStore store) : this(store, null)
        {
        }

        internal NetMonitor(HistoryStore store, Func<MonitorTarget, EchoTarget, string, Task<int>> ask)
        {
            this.store = store;
            this.ask = ask ?? Ask;
        }

        static Task<int> Ask(MonitorTarget target, EchoTarget echo, string dns)
        {
            return echo.MeasureAsync(dns);
        }

        public HistoryStore Store
        {
            get { return store; }
        }

        public bool Active
        {
            get { lock (gate) return tracker != null; }
        }

        public void Apply(MonitorSettings next)
        {
            lock (gate)
            {
                if (disposed || next.Same(current)) return;
                current = next;
                Halt();
                if (!next.On)
                {
                    Raise();
                    return;
                }
                stop = new CancellationTokenSource();
                CancellationToken token = stop.Token;
                Task before = loop;
                loop = Task.Run(delegate { return Run(next, before, token); });
            }
        }

        void Halt()
        {
            if (stop != null)
            {
                stop.Cancel();
                stop = null;
            }
            tracker = null;
        }

        public bool Stop()
        {
            Task running;
            lock (gate)
            {
                current = new MonitorSettings();
                Halt();
                running = loop;
            }
            try
            {
                return running.Wait(StopWait);
            }
            catch (AggregateException)
            {
                return true;
            }
        }

        public void Dispose()
        {
            lock (gate) disposed = true;
            Stop();
            store.Dispose();
        }

        public MonitorView View()
        {
            NetTracker now;
            lock (gate) now = tracker;
            if (now == null)
            {
                MonitorView off = new MonitorView();
                lock (gate) off.On = current.On;
                return off;
            }
            MonitorView v = now.View();
            v.Recording = recording;
            return v;
        }

        void Raise()
        {
            Action h = Updated;
            if (h != null) h();
        }

        static string Mark(string id)
        {
            if (id.Length == 0) return "";
            using (SHA256 sha = SHA256.Create())
            {
                return Bin.Hex(sha.ComputeHash(Encoding.UTF8.GetBytes("eclipse history " + id)), 0, 6);
            }
        }

        static List<MonitorTarget> Plan(MonitorSettings s, IPAddress gateway)
        {
            List<MonitorTarget> list = new List<MonitorTarget>();
            list.Add(new MonitorTarget(MonitorTarget.Gateway, gateway == null ? "" : gateway.ToString()));
            list.Add(new MonitorTarget(MonitorTarget.Cloudflare, DohProvider.Find("cloudflare").Ips[0]));
            list.Add(new MonitorTarget(MonitorTarget.Google, DohProvider.Find("google").Ips[0]));
            if (s.External.Length > 0) list.Add(new MonitorTarget(MonitorTarget.External, s.External));
            if (s.Own.Length > 0) list.Add(new MonitorTarget(MonitorTarget.Own, s.Own));
            return list;
        }

        static EchoTarget Echo(MonitorTarget t, MonitorSettings s)
        {
            if (t.Id == MonitorTarget.Gateway) return t.Host.Length == 0 ? null : new EchoTarget(t.Host, 80, 30, true);
            bool listed = t.Id == MonitorTarget.External ? s.ExternalListed : s.OwnListed;
            return new EchoTarget(t.Host, 443, 60, !listed);
        }

        static void Renew(List<MonitorTarget> plan, EchoTarget[] echoes, MonitorSettings s)
        {
            for (int i = 0; i < echoes.Length; i++) echoes[i] = Echo(plan[i], s);
        }

        static async Task<int> AskDns()
        {
            List<IPEndPoint> servers = PlainDns.Machine();
            if (servers.Count == 0) return LatencyProbe.None;
            byte[] query = DnsMsg.BuildQuery(DnsName, 1);
            for (int attempt = 0; attempt < 2; attempt++)
            {
                Stopwatch sw = Stopwatch.StartNew();
                byte[] r = await PlainDns.QueryAsync(query, attempt == 0 ? servers.GetRange(0, 1) : servers, DnsTimeout).ConfigureAwait(false);
                if (DnsMsg.Good(r)) return (int)Math.Round(sw.Elapsed.TotalMilliseconds);
            }
            return LatencyProbe.Lost;
        }

        static bool LinkUp()
        {
            try
            {
                return NetworkInterface.GetIsNetworkAvailable();
            }
            catch (Exception)
            {
                return true;
            }
        }

        static async Task<bool> Finished(Task work, CancellationToken token)
        {
            using (CancellationTokenSource quit = CancellationTokenSource.CreateLinkedTokenSource(token))
            {
                Task first = await Task.WhenAny(work, Task.Delay(Timeout.Infinite, quit.Token)).ConfigureAwait(false);
                quit.Cancel();
                return first == work && !token.IsCancellationRequested;
            }
        }

        async Task Run(MonitorSettings s, Task before, CancellationToken token)
        {
            try
            {
                await before.ConfigureAwait(false);
            }
            catch (Exception)
            {
            }
            if (token.IsCancellationRequested) return;
            NetTracker live = null;
            int moved = 1;
            NetworkAddressChangedEventHandler handler = delegate { Interlocked.Exchange(ref moved, 1); };
            NetworkChange.NetworkAddressChanged += handler;
            try
            {
                recording = store.Own();
                DateTime trimmed = DateTime.MinValue;
                DateTime learned = DateTime.MinValue;
                DateTime recheck = DateTime.MaxValue;
                Stopwatch clock = Stopwatch.StartNew();
                long dnsDue = 0;
                bool failed = false;
                string net = "";
                List<MonitorTarget> plan = Plan(s, null);
                EchoTarget[] echoes = new EchoTarget[plan.Count];
                Renew(plan, echoes, s);
                Action<MinuteRecord> keep = delegate(MinuteRecord m) { if (recording) store.Add(m); };
                Action<NetEvent> note = delegate(NetEvent e) { if (recording) store.Add(e); };
                live = new NetTracker(plan.ToArray(), s.Seconds, keep, note);
                lock (gate)
                {
                    if (token.IsCancellationRequested) return;
                    tracker = live;
                }
                Raise();
                while (!token.IsCancellationRequested)
                {
                    Stopwatch sw = Stopwatch.StartNew();
                    int pause = s.Seconds * 1000;
                    try
                    {
                        DateTime now = DateTime.UtcNow;
                        bool extra = live.Doubtful;
                        bool fresh = Interlocked.Exchange(ref moved, 0) != 0;
                        if (fresh || now >= recheck)
                        {
                            recheck = fresh ? now.AddSeconds(SettleSeconds) : DateTime.MaxValue;
                            NetInfo info = NetIdentity.Current();
                            if (info.Known && Mark(info.Id) != net)
                            {
                                if (net.Length > 0) Renew(plan, echoes, s);
                                net = Mark(info.Id);
                                learned = DateTime.MinValue;
                            }
                            IPAddress router = NetIdentity.Gateway();
                            if (router != null && router.ToString() != plan[0].Host)
                            {
                                plan[0].Host = router.ToString();
                                echoes[0] = Echo(plan[0], s);
                            }
                        }
                        if (now.Date != trimmed)
                        {
                            trimmed = now.Date;
                            if (!recording) recording = store.Own();
                            if (recording) store.Trim(s.Days, now);
                        }
                        if (now - learned > TimeSpan.FromHours(LearnHours) || now < learned)
                        {
                            learned = now;
                            Study(live, net, now);
                        }
                        Round round = new Round();
                        round.Time = now;
                        round.Net = net;
                        round.Extra = extra;
                        round.Link = LinkUp();
                        Task<int>[] pings = new Task<int>[plan.Count];
                        for (int i = 0; i < pings.Length; i++) pings[i] = echoes[i] == null ? Task.FromResult(LatencyProbe.None) : ask(plan[i], echoes[i], s.Dns);
                        List<Task> work = new List<Task>(pings);
                        Task<int> dns = null;
                        if (!extra && !live.Down && clock.ElapsedMilliseconds >= dnsDue)
                        {
                            dnsDue = clock.ElapsedMilliseconds + DnsSeconds * 1000 - 500;
                            if (!recording) recording = store.Own();
                            dns = AskDns();
                            work.Add(dns);
                        }
                        Task all = Task.WhenAll(work);
                        if (!await Finished(all, token).ConfigureAwait(false)) break;
                        await all.ConfigureAwait(false);
                        round.Ms = new int[pings.Length];
                        for (int i = 0; i < pings.Length; i++) round.Ms[i] = pings[i].Result;
                        if (dns != null) round.Dns = dns.Result;
                        live.Feed(round);
                        if (live.Doubtful) pause = DoubtMs;
                        else if (live.Down) pause = Math.Min(DownMs, pause);
                        failed = false;
                    }
                    catch (Exception ex)
                    {
                        if (!failed) Log.Write(Lang.F("log.monitor", ex.Message));
                        failed = true;
                    }
                    Raise();
                    int left = (int)Math.Max(RestMs, pause - sw.ElapsedMilliseconds);
                    if (!await Finished(Task.Delay(left), token).ConfigureAwait(false)) break;
                }
            }
            catch (Exception ex)
            {
                Log.Write(Lang.F("log.monitor", ex.Message));
            }
            finally
            {
                NetworkChange.NetworkAddressChanged -= handler;
                if (live != null) live.Flush();
                store.Release();
                recording = false;
            }
        }

        void Study(NetTracker live, string net, DateTime now)
        {
            Task work = Task.Run(delegate
            {
                try
                {
                    HistorySlice slice = store.Read(now.AddDays(-PatternDays), now);
                    DateTime recent = now.AddDays(-UsualDays);
                    Pattern pattern = Pattern.Find(slice.Minutes);
                    slice.Minutes.RemoveAll(delegate(MinuteRecord m) { return m.Time < recent; });
                    live.Learn(Baseline.From(slice.Minutes, net), pattern, net);
                }
                catch (Exception ex)
                {
                    Log.Write(Lang.F("log.history", ex.Message));
                }
            });
        }
    }
}
