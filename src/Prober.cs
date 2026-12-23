using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace EclipseConnection
{
    internal sealed class ProbeReport
    {
        public bool Baseline;
        public bool Resolved;
        public string Best = "";
        public readonly List<TestRecord> Records = new List<TestRecord>();
        public string Error;
    }

    internal sealed class ScanReport
    {
        public int Total;
        public int Tried;
        public int Works;
        public int Ms;
        public CustomStrategy Best;
        public string Error;
    }

    internal static class Prober
    {
        public static readonly string[] Hosts = { "discord.com", "gateway.discord.gg", "cdn.discordapp.com" };

        public static IPAddress Resolve(DohClient doh, string host)
        {
            try
            {
                byte[] r = doh.Query(DnsMsg.BuildQuery(host, 1), 4000);
                List<IPAddress> list = DnsMsg.Addresses(r, 1);
                if (list.Count > 0) return list[0];
            }
            catch (Exception)
            {
            }
            try
            {
                foreach (IPAddress a in Dns.GetHostAddresses(host))
                {
                    if (a.AddressFamily == AddressFamily.InterNetwork) return a;
                }
            }
            catch (Exception)
            {
            }
            return null;
        }

        public static int Probe(IPAddress ip, string host, int timeout)
        {
            Stopwatch sw = Stopwatch.StartNew();
            try
            {
                using (TcpClient tcp = new TcpClient(ip.AddressFamily))
                {
                    tcp.NoDelay = true;
                    IAsyncResult ar = tcp.BeginConnect(ip, 443, null, null);
                    if (!ar.AsyncWaitHandle.WaitOne(timeout)) return -1;
                    tcp.EndConnect(ar);
                    tcp.ReceiveTimeout = timeout;
                    tcp.SendTimeout = timeout;
                    using (SslStream ssl = new SslStream(tcp.GetStream(), false))
                    {
                        ssl.AuthenticateAsClient(host);
                        byte[] req = Encoding.ASCII.GetBytes("HEAD / HTTP/1.1\r\nHost: " + host + "\r\nUser-Agent: Mozilla/5.0\r\nAccept: */*\r\nConnection: close\r\n\r\n");
                        ssl.Write(req, 0, req.Length);
                        ssl.Flush();
                        byte[] buf = new byte[64];
                        int got = 0;
                        while (got < 8)
                        {
                            int k = ssl.Read(buf, got, buf.Length - got);
                            if (k <= 0) break;
                            got += k;
                        }
                        if (got >= 5 && Encoding.ASCII.GetString(buf, 0, 5) == "HTTP/") return (int)sw.ElapsedMilliseconds;
                    }
                }
            }
            catch (Exception)
            {
            }
            return -1;
        }

        internal static int ProbeAll(IPAddress[] ips, int timeout)
        {
            int[] results = new int[ips.Length];
            Thread[] workers = new Thread[ips.Length];
            for (int i = 0; i < ips.Length; i++)
            {
                int index = i;
                workers[i] = new Thread(delegate() { results[index] = Probe(ips[index], Hosts[index], timeout); });
                workers[i].IsBackground = true;
                workers[i].Start();
            }
            foreach (Thread t in workers) t.Join(timeout * 3 + 1000);
            long sum = 0;
            foreach (int r in results)
            {
                if (r < 0) return -1;
                sum += r;
            }
            return (int)(sum / results.Length);
        }

        internal static int ProbeTwice(IPAddress[] ips, int timeout)
        {
            int first = ProbeAll(ips, timeout);
            if (first < 0) return -1;
            int second = ProbeAll(ips, timeout);
            return second < 0 ? -1 : (first + second) / 2;
        }

        public static IPAddress[] ResolveAll(DohClient doh)
        {
            IPAddress[] ips = new IPAddress[Hosts.Length];
            for (int i = 0; i < Hosts.Length; i++)
            {
                ips[i] = Resolve(doh, Hosts[i]);
                if (ips[i] == null) return null;
            }
            return ips;
        }

        static void Add(List<CustomStrategy> list, int fooling, int ttl, int repeat, string splits, bool disorder, bool mirror, bool overlap, bool wrap)
        {
            CustomStrategy c = new CustomStrategy();
            c.Fooling = fooling;
            c.FakeTtl = ttl;
            c.Repeat = repeat;
            c.Splits = splits;
            c.Disorder = disorder;
            c.Mirror = mirror;
            c.Overlap = overlap;
            c.Wrap = wrap;
            list.Add(c);
        }

        internal static List<CustomStrategy> Candidates()
        {
            List<CustomStrategy> list = new List<CustomStrategy>();
            foreach (int ttl in new int[] { 2, 3, 4, 5, 6, 7, 8, 10, 12 })
            {
                Add(list, Fool.Ttl, ttl, 1, "", false, false, false, false);
                Add(list, Fool.Ttl, ttl, 1, "1,sni", true, true, false, false);
            }
            int[] kinds = { Fool.AutoTtl, Fool.Md5, Fool.NoAck, Fool.BadSeq, Fool.BadSum, Fool.Md5 | Fool.NoAck };
            foreach (int kind in kinds)
            {
                Add(list, kind, 4, 1, "", false, false, false, false);
                Add(list, kind, 4, 2, "2", true, false, false, false);
                Add(list, kind, 4, 2, "1,sni", true, true, false, false);
                Add(list, kind, 4, 1, "sni", false, true, false, true);
            }
            foreach (int ttl in new int[] { 3, 5, 8 }) Add(list, Fool.Ttl, ttl, 1, "sni", false, true, false, true);
            foreach (string cut in new string[] { "1", "2", "host", "sni", "end", "" })
            {
                Add(list, 0, 4, 1, cut, false, false, true, false);
            }
            Add(list, Fool.AutoTtl, 4, 1, "sni", false, true, true, false);
            Add(list, Fool.Md5, 4, 1, "sni", false, true, true, false);
            foreach (string cut in new string[] { "1", "2", "sni", "host,end", "1,host,sni,end" })
            {
                Add(list, 0, 4, 1, cut, false, false, false, false);
                Add(list, 0, 4, 1, cut, true, false, false, false);
            }
            return list;
        }

        internal static int Risk(CustomStrategy c, ICollection<int> workingTtls)
        {
            if ((c.Fooling & Fool.Ttl) == 0) return 0;
            bool above = workingTtls.Contains(c.FakeTtl + 1) || workingTtls.Contains(c.FakeTtl + 2);
            bool below = workingTtls.Contains(c.FakeTtl - 1) || workingTtls.Contains(c.FakeTtl - 2);
            return above && below ? 10 : 60;
        }

        public static ScanReport DeepScan(AppConfig cfg, Action<string> progress, Func<bool> cancelled)
        {
            ScanReport report = new ScanReport();
            List<CustomStrategy> candidates = Candidates();
            report.Total = candidates.Count;
            DohClient doh = new DohClient(cfg.Dns);
            try
            {
                progress(Lang.T("probe.resolving"));
                IPAddress[] ips = ResolveAll(doh);
                if (ips == null)
                {
                    report.Error = Lang.T("probe.noresolve");
                    return report;
                }
                Engine engine = new Engine(cfg, true);
                engine.Start();
                try
                {
                    List<KeyValuePair<int, CustomStrategy>> good = new List<KeyValuePair<int, CustomStrategy>>();
                    HashSet<int> ttls = new HashSet<int>();
                    foreach (CustomStrategy c in candidates)
                    {
                        if (cancelled())
                        {
                            report.Error = Lang.T("probe.cancelled");
                            return report;
                        }
                        report.Tried++;
                        progress(Lang.F("scan.trying", report.Tried, report.Total, good.Count));
                        engine.SetTest(Strategy.FromCustom(c));
                        Thread.Sleep(30);
                        int ms = ProbeAll(ips, 2200);
                        if (ms < 0) continue;
                        good.Add(new KeyValuePair<int, CustomStrategy>(ms, c));
                        if ((c.Fooling & Fool.Ttl) != 0) ttls.Add(c.FakeTtl);
                    }
                    report.Works = good.Count;
                    good.Sort(delegate(KeyValuePair<int, CustomStrategy> x, KeyValuePair<int, CustomStrategy> y) { return (x.Key + Risk(x.Value, ttls)).CompareTo(y.Key + Risk(y.Value, ttls)); });
                    if (good.Count > 8) good.RemoveRange(8, good.Count - 8);
                    long bestScore = long.MaxValue;
                    for (int i = 0; i < good.Count; i++)
                    {
                        if (cancelled())
                        {
                            report.Error = Lang.T("probe.cancelled");
                            report.Best = null;
                            return report;
                        }
                        progress(Lang.F("scan.final", i + 1, good.Count));
                        engine.SetTest(Strategy.FromCustom(good[i].Value));
                        Thread.Sleep(30);
                        long score = Risk(good[i].Value, ttls);
                        int sum = 0;
                        int passed = 0;
                        for (int round = 0; round < 3; round++)
                        {
                            int ms = ProbeAll(ips, 3000);
                            if (ms < 0)
                            {
                                score += 100000;
                                continue;
                            }
                            sum += ms;
                            passed++;
                        }
                        if (passed < 2) continue;
                        score += sum / passed;
                        if (score >= bestScore) continue;
                        bestScore = score;
                        report.Best = good[i].Value;
                        report.Ms = sum / passed;
                    }
                }
                finally
                {
                    engine.SetTest(null);
                    engine.Stop();
                }
            }
            catch (EngineException ex)
            {
                report.Error = ex.Message;
            }
            catch (Exception ex)
            {
                report.Error = Lang.F("probe.failed", ex.Message);
            }
            finally
            {
                doh.Dispose();
            }
            return report;
        }

        public static ProbeReport Run(AppConfig cfg, Action<string> progress)
        {
            return Run(cfg, progress, null);
        }

        public static ProbeReport Run(AppConfig cfg, Action<string> progress, Func<bool> cancelled)
        {
            ProbeReport report = new ProbeReport();
            Isp isp = Isp.Find(cfg.Isp);
            List<Strategy> order = isp.Ordered(cfg);
            DohClient doh = new DohClient(cfg.Dns);
            try
            {
                progress(Lang.T("probe.resolving"));
                IPAddress[] ips = ResolveAll(doh);
                if (ips == null)
                {
                    report.Error = Lang.T("probe.noresolve");
                    return report;
                }
                report.Resolved = true;
                progress(Lang.T("probe.direct"));
                report.Baseline = ProbeAll(ips, 3500) >= 0;
                Engine engine = new Engine(cfg, true);
                engine.Start();
                try
                {
                    foreach (Strategy s in order)
                    {
                        if (cancelled != null && cancelled())
                        {
                            report.Error = Lang.T("probe.cancelled");
                            break;
                        }
                        progress(Lang.F("probe.trying", s.Name));
                        engine.SetTest(s);
                        Thread.Sleep(60);
                        int ms = ProbeTwice(ips, 4000);
                        TestRecord r = new TestRecord();
                        r.Id = s.Id;
                        r.Ok = ms >= 0;
                        r.Ms = Math.Max(0, ms);
                        report.Records.Add(r);
                        Log.Write(Lang.F(r.Ok ? "log.testok" : "log.testfail", s.Name, r.Ms));
                    }
                }
                finally
                {
                    engine.SetTest(null);
                    engine.Stop();
                }
                foreach (Strategy s in order)
                {
                    TestRecord r = report.Records.Find(delegate(TestRecord x) { return x.Id == s.Id; });
                    if (r != null && r.Ok)
                    {
                        report.Best = s.Id;
                        break;
                    }
                }
            }
            catch (EngineException ex)
            {
                report.Error = ex.Message;
            }
            catch (Exception ex)
            {
                report.Error = Lang.F("probe.failed", ex.Message);
            }
            finally
            {
                doh.Dispose();
            }
            return report;
        }
    }
}
