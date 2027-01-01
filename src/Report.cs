using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.ServiceProcess;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace EclipseConnection
{
    internal enum LinkKind
    {
        Ok,
        Reset,
        Timeout,
        Refused,
        Rejected,
        Failed
    }

    internal sealed class LinkResult
    {
        public LinkKind Kind;
        public int Ms;
        public string Stage = "";

        public bool Reached
        {
            get { return Kind == LinkKind.Ok || Kind == LinkKind.Rejected; }
        }
    }

    internal sealed class ReportFacts
    {
        public bool DohOk;
        public bool AltOk;
        public bool SystemDnsChecked;
        public bool SystemDnsPoisoned;
        public LinkResult Direct;
        public LinkResult Control;
        public int Observed = -1;
        public readonly List<string> Working = new List<string>();
        public string Best = "";
        public bool Tested;
        public bool CurrentOk;
        public string Current = "";
    }

    internal static class ConnectionReport
    {
        const string ControlSni = "www.google.com";

        public static LinkResult Tls(IPAddress ip, string sni, int timeout)
        {
            LinkResult r = new LinkResult();
            Stopwatch sw = Stopwatch.StartNew();
            r.Stage = "tcp";
            try
            {
                using (TcpClient tcp = new TcpClient(ip.AddressFamily))
                {
                    tcp.NoDelay = true;
                    IAsyncResult ar = tcp.BeginConnect(ip, 443, null, null);
                    if (!ar.AsyncWaitHandle.WaitOne(timeout))
                    {
                        r.Kind = LinkKind.Timeout;
                        r.Ms = (int)sw.ElapsedMilliseconds;
                        return r;
                    }
                    tcp.EndConnect(ar);
                    tcp.ReceiveTimeout = timeout;
                    tcp.SendTimeout = timeout;
                    r.Stage = "tls";
                    RemoteCertificateValidationCallback accept = delegate(object s, X509Certificate c, X509Chain ch, SslPolicyErrors e) { return true; };
                    using (SslStream ssl = new SslStream(tcp.GetStream(), false, accept))
                    {
                        ssl.AuthenticateAsClient(sni);
                        r.Kind = LinkKind.Ok;
                    }
                }
            }
            catch (Exception ex)
            {
                r.Kind = Classify(ex);
            }
            r.Ms = (int)sw.ElapsedMilliseconds;
            return r;
        }

        static LinkKind Classify(Exception ex)
        {
            for (Exception e = ex; e != null; e = e.InnerException)
            {
                SocketException se = e as SocketException;
                if (se != null)
                {
                    if (se.SocketErrorCode == SocketError.ConnectionReset || se.SocketErrorCode == SocketError.ConnectionAborted) return LinkKind.Reset;
                    if (se.SocketErrorCode == SocketError.TimedOut) return LinkKind.Timeout;
                    if (se.SocketErrorCode == SocketError.ConnectionRefused) return LinkKind.Refused;
                    return LinkKind.Failed;
                }
                if (e is Win32Exception || e is System.Security.Authentication.AuthenticationException) return LinkKind.Rejected;
            }
            if (ex is IOException) return LinkKind.Rejected;
            return LinkKind.Failed;
        }

        static string Describe(LinkResult r)
        {
            switch (r.Kind)
            {
                case LinkKind.Ok: return Lang.F("rep.link.ok", r.Ms);
                case LinkKind.Reset: return Lang.F("rep.link.reset", r.Ms);
                case LinkKind.Timeout: return Lang.F("rep.link.timeout", r.Ms);
                case LinkKind.Refused: return Lang.F("rep.link.refused", r.Ms);
                case LinkKind.Rejected: return Lang.F("rep.link.rejected", r.Ms);
                default: return Lang.F("rep.link.failed", r.Ms);
            }
        }

        static byte[] Udp(IPAddress server, int port, byte[] query, int timeout)
        {
            try
            {
                byte[] q = (byte[])query.Clone();
                Random rnd = new Random();
                q[0] = (byte)rnd.Next(256);
                q[1] = (byte)rnd.Next(256);
                IPEndPoint ep = new IPEndPoint(server, port);
                using (UdpClient udp = new UdpClient(AddressFamily.InterNetwork))
                {
                    udp.Client.ReceiveTimeout = timeout;
                    udp.Send(q, q.Length, ep);
                    long deadline = Stopwatch.GetTimestamp() + timeout * Stopwatch.Frequency / 1000;
                    while (DohClient.Remaining(deadline) > 0)
                    {
                        IPEndPoint from = null;
                        byte[] r = udp.Receive(ref from);
                        if (ep.Equals(from) && r.Length >= 12 && r[0] == q[0] && r[1] == q[1] && DnsMsg.SameQuestion(q, r)) return r;
                    }
                }
            }
            catch (Exception)
            {
            }
            return null;
        }

        static string Join(List<IPAddress> list)
        {
            if (list == null || list.Count == 0) return Lang.T("rep.noaddr");
            List<string> parts = new List<string>();
            foreach (IPAddress a in list)
            {
                if (parts.Count >= 4) break;
                parts.Add(a.ToString());
            }
            return string.Join(", ", parts.ToArray());
        }

        static bool Overlaps(List<IPAddress> a, List<IPAddress> b)
        {
            foreach (IPAddress x in a)
            {
                foreach (IPAddress y in b)
                {
                    if (x.Equals(y)) return true;
                }
            }
            return false;
        }

        static string Windows()
        {
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey("SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion"))
                {
                    if (k != null)
                    {
                        string name = k.GetValue("ProductName") as string ?? "Windows";
                        string display = k.GetValue("DisplayVersion") as string ?? "";
                        string build = k.GetValue("CurrentBuild") as string ?? "";
                        int b;
                        if (int.TryParse(build, NumberStyles.Integer, CultureInfo.InvariantCulture, out b) && b >= 22000) name = name.Replace("Windows 10", "Windows 11");
                        return (name + " " + display + " (" + build + ")").Replace("  ", " ");
                    }
                }
            }
            catch (Exception)
            {
            }
            return Environment.OSVersion.VersionString;
        }

        static int NetRelease()
        {
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey("SOFTWARE\\Microsoft\\NET Framework Setup\\NDP\\v4\\Full"))
                {
                    if (k != null && k.GetValue("Release") is int) return (int)k.GetValue("Release");
                }
            }
            catch (Exception)
            {
            }
            return 0;
        }

        static string Driver()
        {
            try
            {
                using (ServiceController sc = new ServiceController("WinDivert"))
                {
                    bool live = sc.Status == ServiceControllerStatus.Running;
                    return live ? sc.Status.ToString() : (sc.Status + " " + DriverEntry.Values()).Trim();
                }
            }
            catch (Exception)
            {
                return Lang.T("rep.driver.none");
            }
        }

        static string OnOff(bool v)
        {
            return Lang.T(v ? "rep.on" : "rep.off");
        }

        sealed class Writer
        {
            readonly StringBuilder sb = new StringBuilder();

            public void Title(string text)
            {
                if (sb.Length > 0) sb.Append("\r\n");
                sb.Append("■ ").Append(text).Append("\r\n");
            }

            public void Item(string label, string value)
            {
                sb.Append("  ").Append(label).Append(": ").Append(value).Append("\r\n");
            }

            public void Line(string text)
            {
                sb.Append("  ").Append(text).Append("\r\n");
            }

            public override string ToString()
            {
                return sb.ToString();
            }
        }

        static string History()
        {
            DateTime now = DateTime.UtcNow;
            HistoryBucket day = HistoryMath.Total(HistoryStore.Default().Read(now.AddDays(-1), now).Minutes, now.AddDays(-1), now);
            if (day.Minutes == 0) return Lang.T("rep.history.none");
            return Lang.F("rep.history.value", Math.Round(day.Score), Spans.Ms(day.Avg), Spans.Percent(day.Loss), day.Cuts, Spans.Text(day.Minutes * 60));
        }

        public static string Build(AppConfig cfg, bool serviceMode, StatusSnapshot last, Action<string> progress, Func<bool> cancelled)
        {
            Writer w = new Writer();
            ReportFacts f = new ReportFacts();
            f.Current = cfg.Strategy;
            w.Title(Lang.T("rep.title"));
            w.Item(Lang.T("rep.created"), DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
            w.Line(Lang.T("rep.privacy"));

            w.Title(Lang.T("rep.system"));
            w.Item(Lang.T("rep.app"), "Eclipse Connection " + Program.Version);
            w.Item(Lang.T("rep.os"), Windows() + (Environment.Is64BitOperatingSystem ? " x64" : " x86"));
            w.Item(".NET Framework", NetRelease().ToString(CultureInfo.InvariantCulture));
            w.Item(Lang.T("rep.mode"), Lang.T(serviceMode ? "rep.mode.service" : "rep.mode.panel"));
            w.Item(Lang.T("rep.language"), Lang.Current);
            w.Item(Lang.T("rep.driver"), Driver());
            w.Item(Lang.T("rep.policy"), Lang.T("rep.policy." + DriverPolicy.State()));
            bool files = File.Exists(Path.Combine(Paths.AppDir, "WinDivert.dll")) && File.Exists(Path.Combine(Paths.AppDir, Environment.Is64BitOperatingSystem ? "WinDivert64.sys" : "WinDivert32.sys"));
            w.Item(Lang.T("rep.files"), Lang.T(files ? "rep.present" : "rep.missing"));
            string other = Conflicts.Running();
            w.Item(Lang.T("rep.conflicts"), other.Length > 0 ? other : Lang.T("rep.none"));

            w.Title(Lang.T("rep.settings"));
            w.Item(Lang.T("rep.isp"), Isp.Find(cfg.Isp).Name);
            DohProvider chosen = DohProvider.Find(cfg.Dns);
            w.Item(Lang.T("rep.dns"), chosen != null ? chosen.Name : Lang.T("rep.off"));
            w.Item(Lang.T("rep.method"), Strategy.Find(cfg.Strategy, cfg).Name + (cfg.Best.Length > 0 ? " · " + Lang.F("rep.best", Strategy.Find(cfg.Best, cfg).Name) : ""));
            w.Item("QUIC", OnOff(cfg.BlockQuic));
            w.Item(Lang.T("set.reset"), OnOff(cfg.ResetGuard));
            w.Item(Lang.T("set.voice"), OnOff(cfg.VoiceGuard));
            w.Item(Lang.T("set.everywhere"), OnOff(cfg.Everywhere));
            w.Item(Lang.T("set.dnsall"), OnOff(cfg.DnsAll));
            w.Item(Lang.T("set.near"), OnOff(cfg.NearMedia));
            w.Item(Lang.T("set.heal"), OnOff(cfg.SelfHeal));
            w.Item(Lang.T("set.profiles"), OnOff(cfg.Profiles) + (cfg.Profiles ? " · " + Lang.F("rep.saved", cfg.Networks.Count) : ""));
            w.Item(Lang.T("set.lan"), OnOff(cfg.LanShare));
            int enabled = 0;
            foreach (TargetApp t in cfg.Targets)
            {
                if (t.Enabled) enabled++;
            }
            w.Item(Lang.T("rep.targets"), enabled.ToString(CultureInfo.InvariantCulture));
            if (last != null && last.Running)
            {
                w.Item(Lang.T("rep.counters"), Lang.F("rep.counters.v", last.Shaped, last.Dns, last.Ok, last.Failed, last.Resets));
            }
            if (cfg.Speeds.Count > 0)
            {
                SpeedRecord sp = cfg.Speeds[0];
                w.Item(Lang.T("rep.speed"), Lang.F("rep.speed.v", sp.Down.ToString("0.0", CultureInfo.InvariantCulture), sp.Up.ToString("0.0", CultureInfo.InvariantCulture), sp.Ping, sp.Time, OnOff(sp.Protected)));
            }
            w.Item(Lang.T("rep.history"), History());

            w.Title(Lang.T("rep.dnstitle"));
            progress(Lang.T("rep.p.dns"));
            byte[] query = DnsMsg.BuildQuery("discord.com", 1);
            List<IPAddress> trusted = new List<IPAddress>();
            foreach (DohProvider p in DohProvider.All)
            {
                if (cancelled()) return null;
                Stopwatch sw = Stopwatch.StartNew();
                string result;
                try
                {
                    using (DohConnection c = DohConnection.Open(p, p.Ips[0], 4000))
                    {
                        byte[] r = c.Exchange(query);
                        List<IPAddress> list = DnsMsg.Addresses(r, 1);
                        if (list.Count == 0) throw new IOException("empty");
                        f.DohOk = true;
                        foreach (IPAddress a in list)
                        {
                            if (!trusted.Contains(a)) trusted.Add(a);
                        }
                        result = Lang.F("rep.dns.ok", sw.ElapsedMilliseconds, Join(list));
                    }
                }
                catch (Exception)
                {
                    result = Lang.F("rep.dns.fail", sw.ElapsedMilliseconds);
                }
                w.Item("DoH " + p.Name, result);
            }
            string[] altHosts = { "9.9.9.9", "77.88.8.8" };
            int[] altPorts = { 9953, 1253 };
            for (int i = 0; i < altHosts.Length; i++)
            {
                if (cancelled()) return null;
                Stopwatch sw = Stopwatch.StartNew();
                byte[] r = Udp(IPAddress.Parse(altHosts[i]), altPorts[i], query, 2500);
                List<IPAddress> list = DnsMsg.Addresses(r, 1);
                if (list.Count > 0)
                {
                    f.AltOk = true;
                    foreach (IPAddress a in list)
                    {
                        if (!trusted.Contains(a)) trusted.Add(a);
                    }
                }
                w.Item(Lang.F("rep.dns.alt", altHosts[i] + ":" + altPorts[i]), list.Count > 0 ? Lang.F("rep.dns.ok", sw.ElapsedMilliseconds, Join(list)) : Lang.F("rep.dns.fail", sw.ElapsedMilliseconds));
            }
            {
                Stopwatch sw = Stopwatch.StartNew();
                byte[] r = Udp(IPAddress.Parse("1.1.1.1"), 53, query, 2500);
                List<IPAddress> list = DnsMsg.Addresses(r, 1);
                string verdict = list.Count == 0 ? Lang.F("rep.dns.fail", sw.ElapsedMilliseconds)
                    : Lang.F("rep.dns.ok", sw.ElapsedMilliseconds, Join(list)) + (trusted.Count > 0 && !Overlaps(list, trusted) ? " · " + Lang.T("rep.dns.mismatch") : "");
                w.Item(Lang.T("rep.dns.udp53"), verdict);
            }
            {
                Stopwatch sw = Stopwatch.StartNew();
                List<IPAddress> list = new List<IPAddress>();
                try
                {
                    foreach (IPAddress a in System.Net.Dns.GetHostAddresses("discord.com"))
                    {
                        if (a.AddressFamily == AddressFamily.InterNetwork) list.Add(a);
                    }
                }
                catch (Exception)
                {
                }
                string verdict;
                if (list.Count == 0)
                {
                    verdict = Lang.F("rep.dns.fail", sw.ElapsedMilliseconds);
                }
                else
                {
                    f.SystemDnsChecked = trusted.Count > 0;
                    bool bad = false;
                    foreach (IPAddress a in list)
                    {
                        if (!LanAddress.Public(a)) bad = true;
                    }
                    if (trusted.Count > 0 && !Overlaps(list, trusted)) bad = true;
                    f.SystemDnsPoisoned = bad;
                    verdict = Lang.F("rep.dns.ok", sw.ElapsedMilliseconds, Join(list)) + (bad ? " · " + Lang.T("rep.dns.mismatch") : " · " + Lang.T("rep.dns.match"));
                }
                w.Item(Lang.T("rep.dns.system"), verdict);
            }

            if (cancelled()) return null;
            w.Title(Lang.T("rep.near"));
            progress(Lang.T("rep.p.near"));
            NearResult[] distances = NearDns.MeasureAll();
            NearResult closest = NearDns.Choose(distances, cfg.Dns);
            foreach (NearResult n in distances)
            {
                string value = n.Answers > 0 ? Lang.F("rep.near.v", Math.Round(n.Average), n.Answers, n.Times.Length) : Lang.T("rep.none");
                w.Item(n.Provider.Name, value + (n == closest ? " · " + Lang.T("rep.near.pick") : ""));
            }

            w.Title(Lang.T("rep.direct"));
            IPAddress target = trusted.Count > 0 ? trusted[0] : null;
            DohClient doh = new DohClient(cfg.Dns);
            IPAddress[] ips = null;
            try
            {
                if (target == null) target = Prober.Resolve(doh, "discord.com");
                if (target == null)
                {
                    w.Line(Lang.T("probe.noresolve"));
                }
                else
                {
                    if (cancelled()) return null;
                    progress(Lang.T("rep.p.direct"));
                    f.Direct = Tls(target, "discord.com", 5000);
                    f.Control = Tls(target, ControlSni, 5000);
                    w.Item(Lang.F("rep.direct.discord", target), Describe(f.Direct));
                    w.Item(Lang.F("rep.direct.control", target, ControlSni), Describe(f.Control));
                    ips = Prober.ResolveAll(doh);
                }
            }
            finally
            {
                doh.Dispose();
            }

            if (ips != null)
            {
                w.Title(Lang.T("rep.methods"));
                progress(Lang.T("rep.p.methods"));
                Isp isp = Isp.Find(cfg.Isp);
                Engine engine = null;
                string soft = "";
                try
                {
                    engine = new Engine(cfg, true);
                    engine.Start();
                    soft = f.Direct != null && f.Direct.Kind == LinkKind.Ok ? Soft.Open : Prober.FindSoft(engine, ips, cancelled) ?? "";
                    foreach (Strategy s in isp.Ordered(cfg))
                    {
                        if (cancelled()) return null;
                        progress(Lang.F("probe.trying", s.Name));
                        int ms = Prober.ProbeTwice(ips, 4000, engine, s, Soft.Hop(soft));
                        f.Tested = true;
                        if (ms >= 0)
                        {
                            f.Working.Add(s.Name + " (" + ms + " ms)");
                            if (f.Best.Length == 0) f.Best = s.Id;
                            if (s.Id == cfg.Strategy) f.CurrentOk = true;
                        }
                        w.Item(s.Name, ms >= 0 ? Lang.F("rep.method.ok", ms) : Lang.T("rep.method.fail"));
                    }
                    f.Observed = engine.HopTtl(ips[0]);
                }
                catch (Exception ex)
                {
                    w.Line(ex.Message);
                }
                finally
                {
                    if (engine != null) engine.Stop();
                }
                w.Title(Lang.T("rep.ttl"));
                if (f.Best.Length > 0) w.Item(Lang.T("rep.soft"), Soft.Describe(soft));
                if (f.Observed > 0)
                {
                    int initial = f.Observed <= 64 ? 64 : f.Observed <= 128 ? 128 : 255;
                    w.Item(Lang.T("rep.ttl.seen"), f.Observed.ToString(CultureInfo.InvariantCulture));
                    w.Item(Lang.T("rep.ttl.hops"), (initial - f.Observed).ToString(CultureInfo.InvariantCulture));
                    int fake = Engine.FakeTtlFor(f.Observed);
                    w.Item(Lang.T("rep.ttl.fake"), fake > 0 ? fake.ToString(CultureInfo.InvariantCulture) : Lang.T("rep.ttl.nofake"));
                }
                else
                {
                    w.Line(Lang.T("rep.ttl.unknown"));
                }
            }

            w.Title(Lang.T("rep.summary"));
            foreach (string line in Conclude(f, cfg)) w.Line("• " + line);
            return w.ToString();
        }

        public static List<string> Conclude(ReportFacts f, AppConfig cfg)
        {
            List<string> lines = new List<string>();
            if (!f.DohOk && !f.AltOk) lines.Add(Lang.T("rep.c.nodns"));
            else if (!f.DohOk) lines.Add(Lang.T("rep.c.altonly"));
            if (f.SystemDnsPoisoned) lines.Add(Lang.T("rep.c.poisoned"));
            if (f.Direct != null)
            {
                if (f.Direct.Kind == LinkKind.Ok) lines.Add(Lang.T("rep.c.open"));
                else if (f.Direct.Kind == LinkKind.Reset && f.Control != null && f.Control.Reached) lines.Add(Lang.F("rep.c.sni", f.Direct.Ms));
                else if (f.Direct.Kind == LinkKind.Reset) lines.Add(Lang.F("rep.c.reset", f.Direct.Ms));
                else if (f.Control != null && f.Control.Reached) lines.Add(Lang.T("rep.c.dropped"));
                else lines.Add(Lang.T("rep.c.unreachable"));
            }
            if (f.Tested)
            {
                if (f.Working.Count > 0)
                {
                    lines.Add(Lang.F("rep.c.working", string.Join(", ", f.Working.ToArray())));
                    if (f.Best.Length > 0) lines.Add(Lang.F("rep.c.best", Strategy.Find(f.Best, cfg).Name));
                    if (!f.CurrentOk && f.Best != f.Current) lines.Add(Lang.F("rep.c.switch", Strategy.Find(f.Current, cfg).Name));
                }
                else
                {
                    lines.Add(Lang.T("rep.c.none"));
                }
            }
            if (lines.Count == 0) lines.Add(Lang.T("rep.c.unknown"));
            return lines;
        }
    }
}
