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
                        int ms = ProbeAll(ips, 4000);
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
