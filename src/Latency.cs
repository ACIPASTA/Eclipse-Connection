using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace EclipseConnection
{
    internal sealed class LatencyStats
    {
        public int Samples;
        public int Ms = -1;
        public int Jitter;
        public int Loss;

        public static LatencyStats From(IList<int> samples)
        {
            LatencyStats s = new LatencyStats();
            s.Samples = samples.Count;
            List<int> good = new List<int>();
            foreach (int v in samples)
            {
                if (v >= 0) good.Add(v);
            }
            if (samples.Count > 0) s.Loss = (int)Math.Round((samples.Count - good.Count) * 100.0 / samples.Count);
            if (good.Count == 0) return s;
            long moves = 0;
            for (int i = 1; i < good.Count; i++) moves += Math.Abs(good[i] - good[i - 1]);
            s.Jitter = good.Count > 1 ? (int)Math.Round(moves / (double)(good.Count - 1)) : 0;
            List<int> sorted = new List<int>(good);
            sorted.Sort();
            s.Ms = sorted[sorted.Count / 2];
            return s;
        }
    }

    internal static class LatencyProbe
    {
        public static int Icmp(IPAddress ip, int timeout)
        {
            try
            {
                using (Ping ping = new Ping())
                {
                    PingReply reply = ping.Send(ip, timeout, new byte[32]);
                    return reply != null && reply.Status == IPStatus.Success ? (int)reply.RoundtripTime : -1;
                }
            }
            catch (Exception)
            {
                return -1;
            }
        }

        public static int Tcp(IPAddress ip, int port, int timeout)
        {
            try
            {
                using (TcpClient tcp = new TcpClient(ip.AddressFamily))
                {
                    Stopwatch sw = Stopwatch.StartNew();
                    IAsyncResult ar = tcp.BeginConnect(ip, port, null, null);
                    if (!ar.AsyncWaitHandle.WaitOne(timeout)) return -1;
                    tcp.EndConnect(ar);
                    return (int)Math.Round(sw.Elapsed.TotalMilliseconds);
                }
            }
            catch (Exception)
            {
                return -1;
            }
        }
    }

    internal sealed class LatencyMonitor
    {
        public const string Host = "gateway.discord.gg";
        public const int Window = 30;
        const int Timeout = 1500;
        const int Port = 443;

        readonly object gate = new object();
        readonly List<int> samples = new List<int>();
        IPAddress target;
        DateTime expires = DateTime.MinValue;
        bool icmpWorks;
        bool useTcp;

        public int[] Samples
        {
            get
            {
                lock (gate)
                {
                    return samples.ToArray();
                }
            }
        }

        public void Reset()
        {
            lock (gate)
            {
                samples.Clear();
                target = null;
                expires = DateTime.MinValue;
                icmpWorks = false;
                useTcp = false;
            }
        }

        public void Add(int ms)
        {
            lock (gate)
            {
                samples.Add(ms);
                if (samples.Count > Window) samples.RemoveRange(0, samples.Count - Window);
            }
        }

        static IPAddress Resolve(string dns)
        {
            using (DohClient doh = new DohClient(dns))
            {
                List<IPAddress> list = DnsMsg.Addresses(doh.Query(DnsMsg.BuildQuery(Host, 1), 4000), 1);
                return list.Count > 0 ? list[0] : null;
            }
        }

        public void Measure(string dns)
        {
            if (target == null || DateTime.UtcNow > expires)
            {
                IPAddress fresh = Resolve(dns);
                if (fresh == null && target == null) return;
                if (fresh != null) target = fresh;
                expires = DateTime.UtcNow.AddMinutes(10);
            }
            int ms = useTcp ? LatencyProbe.Tcp(target, Port, Timeout) : LatencyProbe.Icmp(target, Timeout);
            if (ms >= 0 && !useTcp) icmpWorks = true;
            if (ms < 0 && !useTcp && !icmpWorks)
            {
                ms = LatencyProbe.Tcp(target, Port, Timeout);
                if (ms >= 0) useTcp = true;
            }
            Add(ms);
        }
    }
}
