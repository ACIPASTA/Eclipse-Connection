using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace EclipseConnection
{
    internal sealed class LanAddress
    {
        public readonly IPAddress Address;
        public readonly int Prefix;
        readonly uint addr;
        readonly uint mask;

        public LanAddress(IPAddress address, int prefix)
        {
            Address = address;
            Prefix = Math.Max(8, Math.Min(30, prefix));
            addr = Value(address);
            mask = Prefix == 0 ? 0 : 0xFFFFFFFFu << (32 - Prefix);
        }

        public static uint Value(IPAddress ip)
        {
            byte[] b = ip.GetAddressBytes();
            if (b.Length != 4) return 0;
            return ((uint)b[0] << 24) | ((uint)b[1] << 16) | ((uint)b[2] << 8) | b[3];
        }

        public bool Contains(IPAddress other)
        {
            if (other == null) return false;
            if (other.IsIPv4MappedToIPv6) other = other.MapToIPv4();
            if (other.AddressFamily != AddressFamily.InterNetwork) return false;
            return (Value(other) & mask) == (addr & mask);
        }

        public static bool Private(IPAddress ip)
        {
            uint v = Value(ip);
            return (v >> 24) == 10 || (v >> 20) == 0xAC1 || (v >> 16) == 0xC0A8;
        }

        public static bool Public(IPAddress ip)
        {
            if (ip == null || ip.AddressFamily != AddressFamily.InterNetwork) return false;
            uint v = Value(ip);
            uint a = v >> 24;
            if (a == 0 || a == 10 || a == 127 || a >= 224) return false;
            if ((v >> 22) == 0x191) return false;
            if ((v >> 16) == 0xA9FE) return false;
            if ((v >> 20) == 0xAC1) return false;
            if ((v >> 16) == 0xC0A8) return false;
            return true;
        }

        public override string ToString()
        {
            return Address + "/" + Prefix;
        }
    }

    internal static class Firewall
    {
        const string RuleName = "Eclipse Connection LAN";

        public static void Ensure()
        {
            string output;
            string exe = Paths.Exe;
            if (Shell.Run("netsh.exe", "advfirewall firewall show rule name=\"" + RuleName + "\" verbose", out output) == 0 && Count(output, exe) >= 3) return;
            Remove();
            Add("UDP", "53", exe);
            Add("TCP", "53", exe);
            Add("TCP", "443", exe);
        }

        static int Count(string text, string part)
        {
            int n = 0;
            int i = 0;
            while ((i = text.IndexOf(part, i, StringComparison.OrdinalIgnoreCase)) >= 0)
            {
                n++;
                i += part.Length;
            }
            return n;
        }

        static void Add(string protocol, string port, string exe)
        {
            string output;
            int rc = Shell.Run("netsh.exe", "advfirewall firewall add rule name=\"" + RuleName + "\" dir=in action=allow protocol=" + protocol +
                " localport=" + port + " remoteip=localsubnet profile=private,domain program=\"" + exe + "\" enable=yes", out output);
            if (rc != 0) Log.Write(Lang.F("log.firewall", output));
        }

        public static bool Present()
        {
            return Shell.Run("netsh.exe", "advfirewall firewall show rule name=\"" + RuleName + "\"") == 0;
        }

        public static void Remove()
        {
            Shell.Run("netsh.exe", "advfirewall firewall delete rule name=\"" + RuleName + "\"");
        }
    }

    internal sealed class LanShare : IDisposable
    {
        const int MaxSessions = 256;
        const int MaxPending = 512;
        const int AnswerTtl = 60;
        const int UdpAnswer = 1232;
        const int ListedWait = 3500;
        const int OtherWait = 2000;
        const int SystemWait = 1500;
        const int ConnectWait = 3000;
        const int MaxAddresses = 3;
        const string Canary = "use-application-dns.net";

        sealed class Binding
        {
            public Socket Socket;
            public LanAddress Net;
            public volatile bool Closed;
        }

        readonly Targets targets;
        readonly DohClient doh;
        readonly DnsCache answers = new DnsCache();
        readonly Action<IPAddress> allow;
        readonly object gate = new object();
        readonly List<Binding> bindings = new List<Binding>();
        readonly HashSet<Socket> live = new HashSet<Socket>();
        string signature = "";
        string addresses = "";
        string error = "";
        volatile bool running;
        volatile HashSet<string> localSuffixes;
        int sessions;
        int pending;
        long queries;
        long connections;

        public LanShare(AppConfig cfg, Action<IPAddress> allow)
        {
            targets = new Targets(cfg.Targets);
            doh = new DohClient(cfg.Dns);
            this.allow = allow;
        }

        public void SetNear(string provider)
        {
            doh.SetNear(provider);
        }

        public bool Listening
        {
            get
            {
                lock (gate)
                {
                    return running && bindings.Count > 0;
                }
            }
        }

        public string Addresses
        {
            get { return addresses; }
        }

        public string Error
        {
            get { return error; }
        }

        public long Queries
        {
            get { return Interlocked.Read(ref queries); }
        }

        public long Connections
        {
            get { return Interlocked.Read(ref connections); }
        }

        public static List<LanAddress> Discover()
        {
            List<LanAddress> list = new List<LanAddress>();
            try
            {
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback || ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                    IPInterfaceProperties props = ni.GetIPProperties();
                    bool gateway = false;
                    foreach (GatewayIPAddressInformation g in props.GatewayAddresses)
                    {
                        if (g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any)) gateway = true;
                    }
                    if (!gateway) continue;
                    foreach (UnicastIPAddressInformation u in props.UnicastAddresses)
                    {
                        if (u.Address.AddressFamily != AddressFamily.InterNetwork || !LanAddress.Private(u.Address)) continue;
                        int prefix = 24;
                        try
                        {
                            prefix = u.PrefixLength;
                        }
                        catch (Exception)
                        {
                        }
                        list.Add(new LanAddress(u.Address, prefix));
                    }
                }
            }
            catch (Exception)
            {
            }
            return list;
        }

        static string Signature(List<LanAddress> list)
        {
            List<string> parts = new List<string>();
            foreach (LanAddress a in list) parts.Add(a.ToString());
            parts.Sort(StringComparer.Ordinal);
            return string.Join(",", parts.ToArray());
        }

        public void Start()
        {
            localSuffixes = LocalNames.Suffixes();
            doh.Warm();
            lock (gate)
            {
                running = true;
                Bind(Discover());
            }
        }

        public void Refresh()
        {
            doh.Reset();
            answers.Clear();
            localSuffixes = LocalNames.Suffixes();
            doh.Warm();
            List<LanAddress> found = Discover();
            lock (gate)
            {
                if (!running || Signature(found) == signature) return;
                Unbind();
                Bind(found);
            }
        }

        void Bind(List<LanAddress> found)
        {
            signature = Signature(found);
            List<string> shown = new List<string>();
            List<string> problems = new List<string>();
            foreach (LanAddress net in found)
            {
                Socket udp = Open(net, SocketType.Dgram, ProtocolType.Udp, 53, problems);
                if (udp != null)
                {
                    try
                    {
                        udp.IOControl(-1744830452, new byte[4], null);
                    }
                    catch (Exception)
                    {
                    }
                    Spawn(UdpLoop, udp, net);
                }
                Socket dns = Open(net, SocketType.Stream, ProtocolType.Tcp, 53, problems);
                if (dns != null) Spawn(DnsAcceptLoop, dns, net);
                Socket proxy = Open(net, SocketType.Stream, ProtocolType.Tcp, 443, problems);
                if (proxy != null) Spawn(ProxyAcceptLoop, proxy, net);
                if (udp != null && proxy != null) shown.Add(net.Address.ToString());
            }
            addresses = string.Join(", ", shown.ToArray());
            if (found.Count == 0) error = Lang.T("lan.nolan");
            else if (problems.Count > 0) error = string.Join(" ", problems.ToArray());
            else error = "";
            if (error.Length > 0) Log.Write(Lang.F("log.lanerror", error));
            else Log.Write(Lang.F("log.lanon", addresses));
        }

        Socket Open(LanAddress net, SocketType type, ProtocolType protocol, int port, List<string> problems)
        {
            Socket s = new Socket(AddressFamily.InterNetwork, type, protocol);
            try
            {
                s.ExclusiveAddressUse = true;
                s.Bind(new IPEndPoint(net.Address, port));
                if (type == SocketType.Stream) s.Listen(64);
                return s;
            }
            catch (SocketException ex)
            {
                s.Close();
                string message = ex.SocketErrorCode == SocketError.AddressAlreadyInUse || ex.SocketErrorCode == SocketError.AccessDenied
                    ? Lang.F("lan.portbusy", (protocol == ProtocolType.Udp ? "UDP " : "TCP ") + port)
                    : Lang.F("lan.bindfail", (protocol == ProtocolType.Udp ? "UDP " : "TCP ") + port, ex.SocketErrorCode);
                if (!problems.Contains(message)) problems.Add(message);
                return null;
            }
        }

        void Spawn(Action<Binding> body, Socket socket, LanAddress net)
        {
            Binding b = new Binding();
            b.Socket = socket;
            b.Net = net;
            bindings.Add(b);
            Thread t = new Thread(delegate() { body(b); });
            t.IsBackground = true;
            t.Name = "eclipse-lan";
            t.Start();
        }

        void Unbind()
        {
            foreach (Binding b in bindings)
            {
                b.Closed = true;
                try
                {
                    b.Socket.Close();
                }
                catch (Exception)
                {
                }
            }
            bindings.Clear();
            addresses = "";
        }

        public void Dispose()
        {
            List<Socket> open;
            lock (gate)
            {
                running = false;
                Unbind();
                open = new List<Socket>(live);
                live.Clear();
            }
            foreach (Socket s in open)
            {
                try
                {
                    s.Close();
                }
                catch (Exception)
                {
                }
            }
            doh.Dispose();
        }

        void Track(Socket s)
        {
            lock (gate)
            {
                if (running) live.Add(s);
            }
        }

        void Forget(Socket s)
        {
            lock (gate)
            {
                live.Remove(s);
            }
            try
            {
                s.Close();
            }
            catch (Exception)
            {
            }
        }

        void UdpLoop(Binding b)
        {
            byte[] buf = new byte[4096];
            while (running && !b.Closed)
            {
                EndPoint from = new IPEndPoint(IPAddress.Any, 0);
                int n;
                try
                {
                    n = b.Socket.ReceiveFrom(buf, ref from);
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch (SocketException ex)
                {
                    if (!running || b.Closed || ex.SocketErrorCode == SocketError.NotSocket || ex.SocketErrorCode == SocketError.Interrupted || ex.SocketErrorCode == SocketError.OperationAborted) break;
                    continue;
                }
                IPEndPoint client = (IPEndPoint)from;
                if (n < 12 || !b.Net.Contains(client.Address)) continue;
                byte[] query = new byte[n];
                Buffer.BlockCopy(buf, 0, query, 0, n);
                bool forward;
                byte[] reply = Answer(query, b.Net.Address, out forward);
                if (!forward)
                {
                    Reply(b.Socket, reply, client);
                    continue;
                }
                if (Interlocked.Increment(ref pending) > MaxPending)
                {
                    Interlocked.Decrement(ref pending);
                    Reply(b.Socket, Failure(query, 2), client);
                    continue;
                }
                Socket socket = b.Socket;
                Task work = Task.Run(delegate { return Relay(socket, query, client); });
            }
        }

        async Task Relay(Socket socket, byte[] query, IPEndPoint client)
        {
            byte[] reply = await ForwardAsync(query, false, client.Address).ConfigureAwait(false);
            Interlocked.Decrement(ref pending);
            Reply(socket, reply, client);
        }

        static void Reply(Socket s, byte[] data, EndPoint to)
        {
            if (data == null) return;
            try
            {
                s.SendTo(data, to);
            }
            catch (Exception)
            {
            }
        }

        void DnsAcceptLoop(Binding b)
        {
            while (running && !b.Closed)
            {
                Socket client;
                try
                {
                    client = b.Socket.Accept();
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch (SocketException)
                {
                    if (!running || b.Closed) break;
                    Thread.Sleep(20);
                    continue;
                }
                if (!Admit(client, b.Net)) continue;
                LanAddress net = b.Net;
                ThreadPool.QueueUserWorkItem(delegate { ServeDnsTcp(client, net); });
            }
        }

        bool Admit(Socket client, LanAddress net)
        {
            IPEndPoint remote = client.RemoteEndPoint as IPEndPoint;
            if (remote == null || !net.Contains(remote.Address) || Interlocked.Increment(ref sessions) > MaxSessions)
            {
                if (remote != null && net.Contains(remote.Address)) Interlocked.Decrement(ref sessions);
                try
                {
                    client.Close();
                }
                catch (Exception)
                {
                }
                return false;
            }
            Track(client);
            return true;
        }

        void ServeDnsTcp(Socket client, LanAddress net)
        {
            try
            {
                client.ReceiveTimeout = 10000;
                client.SendTimeout = 10000;
                for (int i = 0; i < 16 && running; i++)
                {
                    byte[] head = ReadExact(client, 2);
                    if (head == null) break;
                    int n = Bin.U16(head, 0);
                    if (n < 12 || n > 4096) break;
                    byte[] query = ReadExact(client, n);
                    if (query == null) break;
                    bool forward;
                    byte[] reply = Answer(query, net.Address, out forward);
                    if (forward) reply = ForwardAsync(query, true, ((IPEndPoint)client.RemoteEndPoint).Address).GetAwaiter().GetResult();
                    if (reply == null) break;
                    byte[] framed = new byte[reply.Length + 2];
                    Bin.W16(framed, 0, reply.Length);
                    Buffer.BlockCopy(reply, 0, framed, 2, reply.Length);
                    client.Send(framed);
                }
            }
            catch (Exception)
            {
            }
            finally
            {
                Forget(client);
                Interlocked.Decrement(ref sessions);
            }
        }

        static byte[] ReadExact(Socket s, int n)
        {
            byte[] buf = new byte[n];
            int got = 0;
            while (got < n)
            {
                int k = s.Receive(buf, got, n - got, SocketFlags.None);
                if (k <= 0) return null;
                got += k;
            }
            return buf;
        }

        static int QuestionEnd(byte[] q)
        {
            int p = 12;
            while (p < q.Length)
            {
                int l = q[p];
                if (l == 0) return p + 5 <= q.Length ? p + 5 : -1;
                if ((l & 0xC0) != 0) return -1;
                p += 1 + l;
            }
            return -1;
        }

        internal static byte[] Header(byte[] q, int rcode, int answers, out int end)
        {
            end = QuestionEnd(q);
            if (end < 0) end = 12;
            byte[] r = new byte[end];
            Buffer.BlockCopy(q, 0, r, 0, end);
            r[2] = (byte)(0x80 | (q[2] & 0x79));
            r[3] = (byte)(0x80 | (rcode & 15));
            Bin.W16(r, 4, end > 12 ? 1 : 0);
            Bin.W16(r, 6, answers);
            Bin.W16(r, 8, 0);
            Bin.W16(r, 10, 0);
            return r;
        }

        internal static byte[] Failure(byte[] q, int rcode)
        {
            int end;
            return Header(q, rcode, 0, out end);
        }

        internal static byte[] Address(byte[] q, IPAddress local)
        {
            int end;
            byte[] head = Header(q, 0, 1, out end);
            byte[] r = new byte[head.Length + 16];
            Buffer.BlockCopy(head, 0, r, 0, head.Length);
            int p = head.Length;
            r[p] = 0xC0;
            r[p + 1] = 12;
            Bin.W16(r, p + 2, 1);
            Bin.W16(r, p + 4, 1);
            Bin.W32(r, p + 6, AnswerTtl);
            Bin.W16(r, p + 10, 4);
            Buffer.BlockCopy(local.GetAddressBytes(), 0, r, p + 12, 4);
            return r;
        }

        internal byte[] Answer(byte[] q, IPAddress local, out bool forward)
        {
            forward = false;
            string name;
            int qtype;
            int qclass;
            if (!DnsMsg.ParseQuery(q, 0, q.Length, out name, out qtype, out qclass) || QuestionEnd(q) < 0)
            {
                if (q.Length >= 12 && (q[2] & 0x80) == 0) return Failure(q, 1);
                return null;
            }
            Interlocked.Increment(ref queries);
            if (qclass == 1 && (name == Canary || name.EndsWith("." + Canary, StringComparison.Ordinal))) return Failure(q, 3);
            if (qclass == 1 && targets.MatchDomain(name))
            {
                if (qtype == 1) return Address(q, local);
                if (qtype == 28 || qtype == 64 || qtype == 65) return Failure(q, 0);
            }
            forward = true;
            return null;
        }

        async Task<byte[]> Lookup(string name, string key, byte[] query, bool listed, IPAddress client)
        {
            byte[] r = answers.Get(key);
            if (r != null) return r;
            bool local = !listed && LocalNames.Match(name, localSuffixes);
            if (!local && (listed || doh.Ready())) r = await doh.ResolveAsync(query, listed ? ListedWait : OtherWait, listed).ConfigureAwait(false);
            if (!listed && !DnsMsg.Good(r))
            {
                List<IPEndPoint> servers = PlainDns.Machine();
                servers.RemoveAll(delegate(IPEndPoint s) { return s.Address.Equals(client); });
                r = await PlainDns.QueryAsync(query, servers, SystemWait).ConfigureAwait(false) ?? r;
            }
            if (!DnsMsg.Good(r)) return answers.Stale(key) ?? r;
            answers.Put(key, r, DnsMsg.KeepSeconds(r));
            return r;
        }

        async Task<byte[]> ForwardAsync(byte[] q, bool tcp, IPAddress client)
        {
            string name;
            int qtype;
            int qclass;
            if (!DnsMsg.ParseQuery(q, 0, q.Length, out name, out qtype, out qclass) || QuestionEnd(q) < 0) return Failure(q, 1);
            byte[] query = (byte[])q.Clone();
            Bin.W16(query, 0, 0);
            try
            {
                byte[] r = await Lookup(name, name + "/" + qtype + "/" + qclass, query, false, client).ConfigureAwait(false);
                if (DnsMsg.SameQuestion(q, r)) return DnsMsg.AnswerTo(q, r, tcp ? ushort.MaxValue : DnsMsg.UdpLimit(q, UdpAnswer));
            }
            catch (Exception)
            {
            }
            return Failure(q, 2);
        }

        internal byte[] Forward(byte[] q, bool tcp)
        {
            return ForwardAsync(q, tcp, null).GetAwaiter().GetResult();
        }

        void ProxyAcceptLoop(Binding b)
        {
            while (running && !b.Closed)
            {
                Socket client;
                try
                {
                    client = b.Socket.Accept();
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch (SocketException)
                {
                    if (!running || b.Closed) break;
                    Thread.Sleep(20);
                    continue;
                }
                if (!Admit(client, b.Net)) continue;
                ThreadPool.QueueUserWorkItem(delegate { ServeProxy(client); });
            }
        }

        static byte[] ReadHello(Socket s)
        {
            byte[] head = ReadExact(s, 5);
            if (head == null || head[0] != 0x16 || head[1] != 0x03) return null;
            int len = Bin.U16(head, 3);
            if (len < 40 || len > 16384) return null;
            byte[] body = ReadExact(s, len);
            if (body == null) return null;
            byte[] all = new byte[5 + len];
            Buffer.BlockCopy(head, 0, all, 0, 5);
            Buffer.BlockCopy(body, 0, all, 5, len);
            return all;
        }

        internal static string HelloHost(byte[] hello)
        {
            int off;
            int len;
            if (hello == null || !Tls.IsClientHello(hello, 0, hello.Length) || !Tls.FindSni(hello, 0, hello.Length, out off, out len)) return null;
            if (len < 3 || len > 253) return null;
            string host = Tls.ReadHost(hello, off, len);
            foreach (char c in host)
            {
                if (!((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '.' || c == '-')) return null;
            }
            return host.TrimEnd('.');
        }

        List<IPAddress> Resolve(string host)
        {
            byte[] r = Lookup(host, host + "/1/1", DnsMsg.BuildQuery(host, 1), true, null).GetAwaiter().GetResult();
            List<IPAddress> list = DnsMsg.Addresses(r, 1);
            list.RemoveAll(delegate(IPAddress a) { return !LanAddress.Public(a); });
            if (list.Count > MaxAddresses) list.RemoveRange(MaxAddresses, list.Count - MaxAddresses);
            return list;
        }

        Socket Dial(IPAddress ip)
        {
            allow(ip);
            Socket s = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            try
            {
                s.NoDelay = true;
                Track(s);
                IAsyncResult ar = s.BeginConnect(ip, 443, null, null);
                if (ar.AsyncWaitHandle.WaitOne(ConnectWait))
                {
                    s.EndConnect(ar);
                    return s;
                }
            }
            catch (Exception)
            {
            }
            Forget(s);
            return null;
        }

        void ServeProxy(Socket client)
        {
            Socket server = null;
            bool relayed = false;
            try
            {
                client.NoDelay = true;
                client.ReceiveTimeout = 10000;
                client.SendTimeout = 10000;
                byte[] hello = ReadHello(client);
                string host = HelloHost(hello);
                if (host == null || !targets.MatchDomain(host)) return;
                foreach (IPAddress ip in Resolve(host))
                {
                    server = Dial(ip);
                    if (server != null) break;
                }
                if (server == null) return;
                server.SendTimeout = 10000;
                int sent = 0;
                while (sent < hello.Length) sent += server.Send(hello, sent, hello.Length - sent, SocketFlags.None);
                client.ReceiveTimeout = 0;
                client.SendTimeout = 0;
                server.SendTimeout = 0;
                client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, true);
                server.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, true);
                Interlocked.Increment(ref connections);
                relayed = true;
                Relay(client, server);
            }
            catch (Exception)
            {
            }
            finally
            {
                if (!relayed)
                {
                    Forget(client);
                    if (server != null) Forget(server);
                    Interlocked.Decrement(ref sessions);
                }
            }
        }

        async void Relay(Socket client, Socket server)
        {
            try
            {
                using (NetworkStream a = new NetworkStream(client, false))
                using (NetworkStream b = new NetworkStream(server, false))
                {
                    Task up = Pipe(a, b);
                    Task down = Pipe(b, a);
                    await Task.WhenAny(up, down).ConfigureAwait(false);
                    Forget(client);
                    Forget(server);
                    await Task.WhenAll(up, down).ConfigureAwait(false);
                }
            }
            catch (Exception)
            {
            }
            finally
            {
                Forget(client);
                Forget(server);
                Interlocked.Decrement(ref sessions);
            }
        }

        static async Task Pipe(Stream from, Stream to)
        {
            byte[] buf = new byte[8192];
            try
            {
                while (true)
                {
                    int n = await from.ReadAsync(buf, 0, buf.Length).ConfigureAwait(false);
                    if (n <= 0) break;
                    await to.WriteAsync(buf, 0, n).ConfigureAwait(false);
                }
            }
            catch (Exception)
            {
            }
        }
    }
}
