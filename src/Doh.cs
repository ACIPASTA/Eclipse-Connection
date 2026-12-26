using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Security;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace EclipseConnection
{
    internal sealed class DohProvider
    {
        public readonly string Id;
        public readonly string Host;
        public readonly string Path;
        public readonly string[] Ips;
        readonly string brand;

        internal DohProvider(string id, string brand, string host, string path, params string[] ips)
        {
            Id = id;
            this.brand = brand;
            Host = host;
            Path = path;
            Ips = ips;
        }

        public string Name
        {
            get { return Id == "adguard" ? Lang.F("dns.unfiltered", brand) : brand; }
        }

        public static readonly DohProvider[] All = new DohProvider[]
        {
            new DohProvider("cloudflare", "Cloudflare", "cloudflare-dns.com", "/dns-query", "1.1.1.1", "1.0.0.1"),
            new DohProvider("google", "Google", "dns.google", "/dns-query", "8.8.8.8", "8.8.4.4"),
            new DohProvider("adguard", "AdGuard", "unfiltered.adguard-dns.com", "/dns-query", "94.140.14.140", "94.140.14.141"),
            new DohProvider("opendns", "OpenDNS", "doh.opendns.com", "/dns-query", "146.112.41.2")
        };

        public static DohProvider Find(string id)
        {
            foreach (DohProvider p in All)
            {
                if (string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase)) return p;
            }
            return null;
        }

        public static List<DohProvider> Chain(string preferred)
        {
            List<DohProvider> list = new List<DohProvider>();
            DohProvider first = Find(preferred);
            if (first != null) list.Add(first);
            foreach (DohProvider p in All)
            {
                if (!list.Contains(p)) list.Add(p);
            }
            return list;
        }
    }

    internal sealed class HttpReply
    {
        const int HeadLimit = 16384;
        const int BodyLimit = 65535;

        public int Code;
        public bool Close;
        public byte[] Body;

        static int LineEnd(byte[] b, int from, int length)
        {
            for (int i = from; i + 1 < length; i++)
            {
                if (b[i] == 13 && b[i + 1] == 10) return i;
            }
            return -1;
        }

        static int BodyStart(byte[] b, int length)
        {
            for (int i = 0; i + 3 < length; i++)
            {
                if (b[i] == 13 && b[i + 1] == 10 && b[i + 2] == 13 && b[i + 3] == 10) return i + 4;
            }
            return -1;
        }

        static byte[] Slice(byte[] b, int start, int size)
        {
            byte[] r = new byte[size];
            Buffer.BlockCopy(b, start, r, 0, size);
            return r;
        }

        static byte[] Unchunk(byte[] b, int p, int length)
        {
            MemoryStream body = new MemoryStream();
            while (true)
            {
                int end = LineEnd(b, p, length);
                if (end < 0) return null;
                string line = Encoding.ASCII.GetString(b, p, end - p);
                int semi = line.IndexOf(';');
                int size = Convert.ToInt32((semi < 0 ? line : line.Substring(0, semi)).Trim(), 16);
                p = end + 2;
                if (size < 0 || body.Length + size > BodyLimit) throw new IOException("size");
                if (size == 0)
                {
                    while (true)
                    {
                        end = LineEnd(b, p, length);
                        if (end < 0) return null;
                        if (end == p) return body.ToArray();
                        p = end + 2;
                    }
                }
                if (p + size + 2 > length) return null;
                body.Write(b, p, size);
                p += size + 2;
            }
        }

        public static HttpReply Read(byte[] b, int length, bool ended)
        {
            int start = BodyStart(b, length);
            if (start < 0)
            {
                if (ended || length > HeadLimit) throw new IOException("head");
                return null;
            }
            string[] lines = Encoding.ASCII.GetString(b, 0, start - 4).Split(new string[] { "\r\n" }, StringSplitOptions.None);
            string[] status = lines[0].Split(' ');
            HttpReply r = new HttpReply();
            if (!lines[0].StartsWith("HTTP/1.", StringComparison.Ordinal) || status.Length < 2
                || !int.TryParse(status[1], NumberStyles.None, CultureInfo.InvariantCulture, out r.Code)) throw new IOException("status");
            r.Close = status[0] == "HTTP/1.0";
            bool chunked = false;
            int size = -1;
            for (int i = 1; i < lines.Length; i++)
            {
                int colon = lines[i].IndexOf(':');
                if (colon <= 0) continue;
                string key = lines[i].Substring(0, colon).Trim().ToLowerInvariant();
                string value = lines[i].Substring(colon + 1).Trim().ToLowerInvariant();
                if (key == "content-length") size = int.Parse(value, NumberStyles.None, CultureInfo.InvariantCulture);
                else if (key == "transfer-encoding" && value.Contains("chunked")) chunked = true;
                else if (key == "connection" && value.Contains("close")) r.Close = true;
            }
            if (size > BodyLimit || length - start > BodyLimit * 2) throw new IOException("size");
            if (chunked)
            {
                r.Body = Unchunk(b, start, length);
            }
            else if (size >= 0)
            {
                if (length - start >= size) r.Body = Slice(b, start, size);
            }
            else
            {
                r.Close = true;
                if (ended) r.Body = Slice(b, start, length - start);
            }
            if (r.Body != null) return r;
            if (ended) throw new IOException("eof");
            return null;
        }
    }

    internal sealed class DohConnection : IDisposable
    {
        public readonly DohProvider Provider;
        public readonly string Ip;
        public long LastUsed;
        public bool Reusable = true;
        public int Code;
        readonly int patience;
        TcpClient tcp;
        SslStream ssl;
        byte[] buffer = new byte[4096];

        DohConnection(DohProvider provider, string ip, int patience)
        {
            Provider = provider;
            Ip = ip;
            this.patience = patience;
        }

        static async Task<T> Within<T>(Task<T> work, int timeout, DohConnection owner)
        {
            using (CancellationTokenSource stop = new CancellationTokenSource())
            {
                Task first = await Task.WhenAny(work, Task.Delay(timeout, stop.Token)).ConfigureAwait(false);
                if (first != work)
                {
                    owner.Dispose();
                    throw new TimeoutException();
                }
                stop.Cancel();
                return await work.ConfigureAwait(false);
            }
        }

        async Task<DohConnection> Dial()
        {
            IPAddress address = IPAddress.Parse(Ip);
            tcp = new TcpClient(address.AddressFamily);
            tcp.NoDelay = true;
            await tcp.ConnectAsync(address, 443).ConfigureAwait(false);
            ssl = new SslStream(tcp.GetStream(), false);
            await ssl.AuthenticateAsClientAsync(Provider.Host).ConfigureAwait(false);
            LastUsed = Stopwatch.GetTimestamp();
            return this;
        }

        public static async Task<DohConnection> OpenAsync(DohProvider provider, string ip, int timeout)
        {
            DohConnection c = new DohConnection(provider, ip, timeout);
            try
            {
                return await Within(c.Dial(), timeout, c).ConfigureAwait(false);
            }
            catch (Exception)
            {
                c.Dispose();
                throw;
            }
        }

        public static DohConnection Open(DohProvider provider, string ip, int timeout)
        {
            return OpenAsync(provider, ip, timeout).GetAwaiter().GetResult();
        }

        byte[] Request(byte[] query)
        {
            byte[] head = Encoding.ASCII.GetBytes("POST " + Provider.Path + " HTTP/1.1\r\nHost: " + Provider.Host +
                "\r\nUser-Agent: EclipseConnection/" + Program.Version +
                "\r\nAccept: application/dns-message\r\nContent-Type: application/dns-message\r\nContent-Length: " +
                query.Length.ToString(CultureInfo.InvariantCulture) + "\r\n\r\n");
            byte[] all = new byte[head.Length + query.Length];
            Buffer.BlockCopy(head, 0, all, 0, head.Length);
            Buffer.BlockCopy(query, 0, all, head.Length, query.Length);
            return all;
        }

        async Task<byte[]> Talk(byte[] query)
        {
            byte[] request = Request(query);
            await ssl.WriteAsync(request, 0, request.Length).ConfigureAwait(false);
            int filled = 0;
            bool ended = false;
            while (true)
            {
                HttpReply reply = HttpReply.Read(buffer, filled, ended);
                if (reply != null)
                {
                    Code = reply.Code;
                    Reusable = !reply.Close;
                    LastUsed = Stopwatch.GetTimestamp();
                    return reply.Code == 200 && reply.Body.Length >= 12 ? reply.Body : null;
                }
                if (filled == buffer.Length) Array.Resize(ref buffer, filled * 2);
                int n = await ssl.ReadAsync(buffer, filled, buffer.Length - filled).ConfigureAwait(false);
                ended = n <= 0;
                filled += Math.Max(n, 0);
            }
        }

        public Task<byte[]> ExchangeAsync(byte[] query, int timeout)
        {
            return Within(Talk(query), timeout, this);
        }

        public bool Alive
        {
            get
            {
                try
                {
                    return !tcp.Client.Poll(0, SelectMode.SelectRead);
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }

        public byte[] Exchange(byte[] query)
        {
            return ExchangeAsync(query, patience).GetAwaiter().GetResult();
        }

        public void Dispose()
        {
            try
            {
                if (tcp != null) tcp.Close();
            }
            catch (Exception)
            {
            }
            try
            {
                if (ssl != null) ssl.Dispose();
            }
            catch (Exception)
            {
            }
        }
    }

    internal static class PlainDns
    {
        public static readonly IPEndPoint[] Alternates =
        {
            new IPEndPoint(IPAddress.Parse("9.9.9.9"), 9953),
            new IPEndPoint(IPAddress.Parse("77.88.8.8"), 1253)
        };

        const int MachineSeconds = 30;
        static readonly Random random = new Random();
        static readonly object gate = new object();
        static List<IPEndPoint> machine;
        static long machineStamp;

        public static List<IPEndPoint> Machine()
        {
            lock (gate)
            {
                long now = Stopwatch.GetTimestamp();
                if (machine == null || now - machineStamp > Stopwatch.Frequency * MachineSeconds)
                {
                    machine = Discover();
                    machineStamp = now;
                }
                return new List<IPEndPoint>(machine);
            }
        }

        static List<IPEndPoint> Discover()
        {
            List<IPEndPoint> list = new List<IPEndPoint>();
            try
            {
                HashSet<IPAddress> own = new HashSet<IPAddress>();
                List<IPAddress> servers = new List<IPAddress>();
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    IPInterfaceProperties props = ni.GetIPProperties();
                    foreach (UnicastIPAddressInformation u in props.UnicastAddresses) own.Add(u.Address);
                    servers.AddRange(props.DnsAddresses);
                }
                foreach (IPAddress a in servers)
                {
                    if (a.AddressFamily != AddressFamily.InterNetwork || IPAddress.IsLoopback(a) || !own.Add(a)) continue;
                    list.Add(new IPEndPoint(a, 53));
                    if (list.Count == 3) break;
                }
            }
            catch (Exception)
            {
            }
            return list;
        }

        static async Task<byte[]> Ask(byte[] query, IPEndPoint server, int timeout)
        {
            byte[] q = (byte[])query.Clone();
            lock (random)
            {
                q[0] = (byte)random.Next(256);
                q[1] = (byte)random.Next(256);
            }
            try
            {
                using (UdpClient udp = new UdpClient(server.AddressFamily))
                using (CancellationTokenSource stop = new CancellationTokenSource(timeout))
                using (stop.Token.Register(udp.Close))
                {
                    await udp.SendAsync(q, q.Length, server).ConfigureAwait(false);
                    while (true)
                    {
                        UdpReceiveResult got = await udp.ReceiveAsync().ConfigureAwait(false);
                        byte[] r = got.Buffer;
                        if (!server.Equals(got.RemoteEndPoint) || r.Length < 12 || r[0] != q[0] || r[1] != q[1] || (r[2] & 0x80) == 0) continue;
                        if (!DnsMsg.SameQuestion(q, r)) continue;
                        r[0] = query[0];
                        r[1] = query[1];
                        return r;
                    }
                }
            }
            catch (Exception)
            {
                return null;
            }
        }

        public static async Task<byte[]> QueryAsync(byte[] query, IEnumerable<IPEndPoint> servers, int timeout)
        {
            if (query == null || query.Length < 17) return null;
            List<Task<byte[]>> running = new List<Task<byte[]>>();
            foreach (IPEndPoint server in servers) running.Add(Ask(query, server, timeout));
            while (running.Count > 0)
            {
                Task<byte[]> done = await Task.WhenAny(running).ConfigureAwait(false);
                running.Remove(done);
                byte[] r = await done.ConfigureAwait(false);
                if (r != null) return r;
            }
            return null;
        }
    }

    internal sealed class DohClient : IDisposable
    {
        const int HedgeDelay = 300;
        const int StepLimit = 1500;
        const int AttemptLimit = 3000;
        const int FallbackLimit = 1500;
        const int CheckLimit = 3000;
        const int MaxConnections = 20;
        const int MaxIdle = 8;
        const int IdleSeconds = 55;
        const int SlowRest = 2;
        const int FailureRest = 60;
        const int RecentSeconds = 10;
        const string CheckName = "discord.com";

        sealed class Endpoint
        {
            public DohProvider Provider;
            public string Ip;
            public int Failures;
            public bool Trying;
            public long Rest;
            public long Good;
            public readonly List<DohConnection> Idle = new List<DohConnection>();
            public readonly SemaphoreSlim Slots = new SemaphoreSlim(MaxConnections, MaxConnections);
        }

        sealed class Race
        {
            public volatile bool Over;
            public volatile bool Reached;
        }

        readonly List<Endpoint> endpoints = new List<Endpoint>();
        readonly object gate = new object();
        string near = "";
        bool checking;
        volatile bool disposed;

        public DohClient(string preferred) : this(DohProvider.Chain(preferred))
        {
        }

        internal DohClient(List<DohProvider> chain)
        {
            for (int i = 0; i < chain.Count; i++)
            {
                if (i == 0)
                {
                    foreach (string ip in chain[i].Ips) Add(chain[i], ip);
                }
                else
                {
                    Add(chain[i], chain[i].Ips[0]);
                }
            }
            for (int i = 1; i < chain.Count; i++)
            {
                for (int k = 1; k < chain[i].Ips.Length; k++) Add(chain[i], chain[i].Ips[k]);
            }
        }

        void Add(DohProvider provider, string ip)
        {
            Endpoint e = new Endpoint();
            e.Provider = provider;
            e.Ip = ip;
            endpoints.Add(e);
        }

        public void SetNear(string id)
        {
            lock (gate)
            {
                near = id ?? "";
            }
        }

        public bool Ready()
        {
            long now = Stopwatch.GetTimestamp();
            bool rested = false;
            lock (gate)
            {
                foreach (Endpoint e in endpoints)
                {
                    if (e.Failures == 0) return true;
                    if (e.Rest <= now) rested = true;
                }
            }
            if (rested) Warm();
            return false;
        }

        public void Warm()
        {
            lock (gate)
            {
                if (checking || disposed) return;
                checking = true;
            }
            Task work = Task.Run((Func<Task>)Check);
        }

        async Task Check()
        {
            try
            {
                await QueryAsync(DnsMsg.BuildQuery(CheckName, 1), CheckLimit, false).ConfigureAwait(false);
            }
            finally
            {
                lock (gate) checking = false;
            }
        }

        public void Reset()
        {
            lock (gate)
            {
                foreach (Endpoint e in endpoints)
                {
                    foreach (DohConnection c in e.Idle) c.Dispose();
                    e.Idle.Clear();
                    e.Failures = 0;
                    e.Trying = false;
                    e.Rest = 0;
                }
            }
        }

        DohConnection Take(Endpoint e)
        {
            long limit = Stopwatch.GetTimestamp() - Stopwatch.Frequency * IdleSeconds;
            lock (gate)
            {
                while (e.Idle.Count > 0)
                {
                    DohConnection c = e.Idle[e.Idle.Count - 1];
                    e.Idle.RemoveAt(e.Idle.Count - 1);
                    if (c.LastUsed > limit && c.Alive) return c;
                    c.Dispose();
                }
            }
            return null;
        }

        void Give(Endpoint e, DohConnection c)
        {
            lock (gate)
            {
                if (!disposed && c.Reusable && e.Idle.Count < MaxIdle)
                {
                    e.Idle.Add(c);
                    return;
                }
            }
            c.Dispose();
        }

        internal static int Remaining(long deadline)
        {
            long left = (deadline - Stopwatch.GetTimestamp()) * 1000 / Stopwatch.Frequency;
            return left <= 0 ? 0 : (int)Math.Min(left, int.MaxValue);
        }

        List<Endpoint> Order(bool nearby)
        {
            long now = Stopwatch.GetTimestamp();
            List<Endpoint> ready = new List<Endpoint>();
            List<Endpoint> resting = new List<Endpoint>();
            lock (gate)
            {
                int front = 0;
                foreach (Endpoint e in endpoints)
                {
                    if (e.Rest > now)
                    {
                        resting.Add(e);
                        continue;
                    }
                    if (e.Failures > 0)
                    {
                        e.Trying = true;
                        e.Rest = now + Stopwatch.Frequency * SlowRest;
                    }
                    if (nearby && e.Provider.Id == near) ready.Insert(front++, e);
                    else ready.Add(e);
                }
                resting.Sort(delegate(Endpoint x, Endpoint y) { return x.Rest.CompareTo(y.Rest); });
            }
            ready.AddRange(resting);
            return ready;
        }

        void Mark(Endpoint e, bool ok)
        {
            long now = Stopwatch.GetTimestamp();
            lock (gate)
            {
                if (ok)
                {
                    e.Good = now;
                    e.Failures = 0;
                    e.Trying = false;
                    e.Rest = 0;
                    return;
                }
                if (e.Failures > 0 && !e.Trying && e.Rest > now) return;
                e.Trying = false;
                e.Failures = Math.Min(e.Failures + 1, 6);
                e.Rest = now + Stopwatch.Frequency * Math.Min(FailureRest, 1 << e.Failures);
            }
        }

        void Slow(Endpoint e)
        {
            lock (gate)
            {
                if (e.Failures == 0) e.Rest = Stopwatch.GetTimestamp() + Stopwatch.Frequency * SlowRest;
            }
        }

        void Lost(List<Endpoint> asked)
        {
            long recent = Stopwatch.GetTimestamp() - Stopwatch.Frequency * RecentSeconds;
            foreach (Endpoint e in asked)
            {
                bool answered;
                lock (gate) answered = e.Good != 0 && e.Good > recent;
                if (!answered) Mark(e, false);
            }
        }

        async Task<DohConnection> Connect(Endpoint e, Race race)
        {
            try
            {
                DohConnection c = await DohConnection.OpenAsync(e.Provider, e.Ip, StepLimit).ConfigureAwait(false);
                race.Reached = true;
                return c;
            }
            catch (Exception)
            {
                if (!disposed) Mark(e, false);
                return null;
            }
        }

        async Task<byte[]> Attempt(Endpoint e, byte[] query, Race race)
        {
            long deadline = Stopwatch.GetTimestamp() + Stopwatch.Frequency * AttemptLimit / 1000;
            if (!await e.Slots.WaitAsync(AttemptLimit).ConfigureAwait(false)) return null;
            try
            {
                while (!race.Over && !disposed && Remaining(deadline) > 0)
                {
                    DohConnection c = Take(e);
                    bool reused = c != null;
                    if (!reused) c = await Connect(e, race).ConfigureAwait(false);
                    if (c == null) return null;
                    bool broken = false;
                    try
                    {
                        byte[] r = await c.ExchangeAsync(query, StepLimit).ConfigureAwait(false);
                        race.Reached = true;
                        Give(e, c);
                        if (r != null && !DnsMsg.SameQuestion(query, r)) return null;
                        if (r != null || (c.Code != 400 && c.Code != 413 && c.Code != 415)) Mark(e, r != null);
                        return r;
                    }
                    catch (TimeoutException)
                    {
                    }
                    catch (Exception)
                    {
                        broken = true;
                    }
                    c.Dispose();
                    if (reused) continue;
                    if (broken && !disposed) Mark(e, false);
                    return null;
                }
                return null;
            }
            finally
            {
                e.Slots.Release();
            }
        }

        static async Task<int> First(List<Task<byte[]>> running, int pause)
        {
            using (CancellationTokenSource stop = new CancellationTokenSource())
            {
                List<Task> all = new List<Task>(running.Count + 1);
                foreach (Task<byte[]> t in running) all.Add(t);
                Task timer = Task.Delay(pause, stop.Token);
                all.Add(timer);
                Task done = await Task.WhenAny(all).ConfigureAwait(false);
                stop.Cancel();
                return done == timer ? -1 : all.IndexOf(done);
            }
        }

        public async Task<byte[]> QueryAsync(byte[] query, int timeout, bool nearby)
        {
            long deadline = Stopwatch.GetTimestamp() + timeout * Stopwatch.Frequency / 1000;
            List<Endpoint> order = Order(nearby);
            List<Endpoint> started = new List<Endpoint>();
            List<Task<byte[]>> running = new List<Task<byte[]>>();
            Race race = new Race();
            byte[] weak = null;
            int next = 0;
            try
            {
                while (!disposed && Remaining(deadline) > 0)
                {
                    if (next < order.Count)
                    {
                        started.Add(order[next]);
                        running.Add(Attempt(order[next], query, race));
                        next++;
                    }
                    else if (running.Count == 0)
                    {
                        break;
                    }
                    int left = Remaining(deadline);
                    int i = await First(running, next < order.Count ? Math.Min(HedgeDelay, left) : left).ConfigureAwait(false);
                    if (i < 0) continue;
                    byte[] r = await running[i].ConfigureAwait(false);
                    if (DnsMsg.Good(r))
                    {
                        for (int k = 0; k < i; k++) Slow(started[k]);
                        return r;
                    }
                    if (r != null) weak = r;
                    running.RemoveAt(i);
                    started.RemoveAt(i);
                }
            }
            finally
            {
                race.Over = true;
            }
            if (weak == null && !race.Reached && !disposed) Lost(order);
            return weak;
        }

        public async Task<byte[]> ResolveAsync(byte[] query, int timeout, bool listed)
        {
            bool down = listed && !Ready();
            byte[] r = down ? await PlainDns.QueryAsync(query, PlainDns.Alternates, FallbackLimit).ConfigureAwait(false) : null;
            if (r == null) r = await QueryAsync(query, timeout, !listed).ConfigureAwait(false);
            if (r != null || !listed || down || disposed) return r;
            return await PlainDns.QueryAsync(query, PlainDns.Alternates, FallbackLimit).ConfigureAwait(false);
        }

        public byte[] Query(byte[] query, int timeout)
        {
            return ResolveAsync(query, timeout, true).GetAwaiter().GetResult();
        }

        public void Dispose()
        {
            disposed = true;
            Reset();
        }
    }
}
