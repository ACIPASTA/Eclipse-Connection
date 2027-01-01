using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading.Tasks;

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
        public const int Lost = -1;
        public const int None = -2;

        public static async Task<int> IcmpAsync(IPAddress ip, int timeout)
        {
            try
            {
                using (Ping ping = new Ping())
                {
                    PingReply reply = await ping.SendPingAsync(ip, timeout, new byte[32]).ConfigureAwait(false);
                    return reply != null && reply.Status == IPStatus.Success ? (int)reply.RoundtripTime : Lost;
                }
            }
            catch (Exception)
            {
                return Lost;
            }
        }

        public static async Task<int> TcpAsync(IPAddress ip, int port, int timeout)
        {
            try
            {
                using (TcpClient tcp = new TcpClient(ip.AddressFamily))
                {
                    Stopwatch sw = Stopwatch.StartNew();
                    Task connect = tcp.ConnectAsync(ip, port);
                    if (await Task.WhenAny(connect, Task.Delay(timeout)).ConfigureAwait(false) != connect)
                    {
                        Task quiet = connect.ContinueWith(delegate(Task t) { GC.KeepAlive(t.Exception); }, TaskContinuationOptions.OnlyOnFaulted);
                        return Lost;
                    }
                    await connect.ConfigureAwait(false);
                    return (int)Math.Round(sw.Elapsed.TotalMilliseconds);
                }
            }
            catch (Exception)
            {
                return Lost;
            }
        }

        public static int Icmp(IPAddress ip, int timeout)
        {
            return IcmpAsync(ip, timeout).GetAwaiter().GetResult();
        }

        public static int Tcp(IPAddress ip, int port, int timeout)
        {
            return TcpAsync(ip, port, timeout).GetAwaiter().GetResult();
        }
    }

    internal sealed class EchoTarget
    {
        const int Timeout = 1500;
        const int ResolveLimit = 4000;
        const int ResolveMinutes = 10;

        readonly string host;
        readonly int port;
        readonly int retrySeconds;
        readonly bool systemNames;
        readonly bool literal;
        IPAddress address;
        DateTime expires = DateTime.MinValue;
        DateTime retry = DateTime.MinValue;
        bool icmpWorks;
        bool useTcp;

        public EchoTarget(string host, int port, int retrySeconds, bool systemNames)
        {
            this.host = host;
            this.port = port;
            this.retrySeconds = retrySeconds;
            this.systemNames = systemNames;
            literal = IPAddress.TryParse(host, out address);
        }

        public bool Answered
        {
            get { return icmpWorks || useTcp; }
        }

        static IPAddress Pick(IEnumerable<IPAddress> list)
        {
            IPAddress other = null;
            foreach (IPAddress a in list)
            {
                if (a.AddressFamily == AddressFamily.InterNetwork) return a;
                if (other == null) other = a;
            }
            return other;
        }

        async Task<IPAddress> Resolve(string dns)
        {
            bool local = systemNames && LocalNames.Match(host, LocalNames.Suffixes());
            if (!local)
            {
                using (DohClient doh = new DohClient(dns))
                {
                    byte[] reply = await doh.ResolveAsync(DnsMsg.BuildQuery(host, 1), ResolveLimit, true).ConfigureAwait(false);
                    IPAddress found = Pick(DnsMsg.Addresses(reply, 1));
                    if (found != null || !systemNames) return found;
                }
            }
            try
            {
                return Pick(await Dns.GetHostAddressesAsync(host).ConfigureAwait(false));
            }
            catch (Exception)
            {
                return null;
            }
        }

        public async Task<int> MeasureAsync(string dns)
        {
            if (!literal && (address == null || DateTime.UtcNow > expires))
            {
                if (address == null && DateTime.UtcNow < retry) return LatencyProbe.None;
                IPAddress fresh = await Resolve(dns).ConfigureAwait(false);
                if (fresh == null && address == null)
                {
                    retry = DateTime.UtcNow.AddSeconds(retrySeconds);
                    return LatencyProbe.None;
                }
                if (fresh != null) address = fresh;
                expires = DateTime.UtcNow.AddMinutes(ResolveMinutes);
            }
            int ms = useTcp
                ? await LatencyProbe.TcpAsync(address, port, Timeout).ConfigureAwait(false)
                : await LatencyProbe.IcmpAsync(address, Timeout).ConfigureAwait(false);
            if (useTcp) return ms;
            if (ms >= 0) icmpWorks = true;
            if (ms >= 0 || icmpWorks) return ms;
            ms = await LatencyProbe.TcpAsync(address, port, Timeout).ConfigureAwait(false);
            if (ms >= 0) useTcp = true;
            return ms;
        }
    }

    internal sealed class LatencyMonitor
    {
        public const string Host = "gateway.discord.gg";
        public const int Window = 30;
        const int Port = 443;

        readonly object gate = new object();
        readonly List<int> samples = new List<int>();
        EchoTarget target = new EchoTarget(Host, Port, 0, false);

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
                target = new EchoTarget(Host, Port, 0, false);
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

        public void Measure(string dns)
        {
            EchoTarget now;
            lock (gate) now = target;
            int ms = now.MeasureAsync(dns).GetAwaiter().GetResult();
            if (ms != LatencyProbe.None) Add(ms);
        }
    }
}
