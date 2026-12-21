using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Threading;

namespace EclipseConnection
{
    internal sealed class EngineStats
    {
        public long Seen;
        public long Shaped;
        public long Dns;
        public long Quic;
        public long Voice;
    }

    internal sealed class EngineException : Exception
    {
        public EngineException(string message) : base(message)
        {
        }
    }

    internal sealed class Engine
    {
        const int BufferSize = 65575;
        const int MaxSegment = 1200;
        const int FlowTimeout = 6;
        const string HealthFilter = "inbound and !loopback and tcp and ((tcp.Syn and tcp.Ack) or tcp.Rst or (tcp.PayloadLength > 5 and tcp.Payload[0] == 22 and tcp.Payload[5] == 2))";
        const string HopFilter = "inbound and !loopback and tcp.Syn and tcp.Ack";

        sealed class PendingDns
        {
            public byte[] Packet;
            public Pkt Info;
            public DivertAddress Addr;
            public int Id;
        }

        readonly Strategy strategy;
        readonly Targets targets;
        readonly bool dnsEnabled;
        readonly bool dnsAll;
        readonly bool blockQuic;
        readonly bool voiceGuard;
        readonly bool everywhere;
        readonly bool testMode;
        readonly bool watchHealth;
        readonly bool shareSelf;
        readonly HashSet<string> selfTargets = new HashSet<string>(StringComparer.Ordinal);
        readonly Dictionary<string, long> flows = new Dictionary<string, long>(StringComparer.Ordinal);
        int failStreak;
        long succeeded;
        long failed;
        readonly DohClient doh;
        readonly DnsCache cache = new DnsCache();
        readonly Owners owners = new Owners();
        readonly ProcessNames names = new ProcessNames();
        readonly Dictionary<string, int> hops = new Dictionary<string, int>(StringComparer.Ordinal);
        readonly Dictionary<string, List<PendingDns>> pending = new Dictionary<string, List<PendingDns>>(StringComparer.Ordinal);
        readonly byte[] fakeHello;
        readonly byte[] voiceFake = new byte[64];
        readonly int selfPid;
        readonly List<Thread> threads = new List<Thread>();
        readonly object life = new object();
        IntPtr main = IntPtr.Zero;
        IntPtr sniff = IntPtr.Zero;
        volatile bool running;
        volatile bool stopping;
        volatile Strategy test;
        long lastWarn;

        public readonly EngineStats Stats = new EngineStats();

        public Engine(AppConfig cfg, bool testMode)
        {
            this.testMode = testMode;
            strategy = Strategy.Find(cfg.Strategy, cfg);
            if (testMode)
            {
                targets = new Targets(null);
            }
            else
            {
                targets = new Targets(cfg.Targets);
                dnsEnabled = cfg.DnsEnabled;
                dnsAll = cfg.DnsAll;
                blockQuic = cfg.BlockQuic;
                voiceGuard = cfg.VoiceGuard;
                everywhere = cfg.Everywhere;
                watchHealth = true;
                shareSelf = cfg.LanShare;
            }
            doh = new DohClient(cfg.Dns);
            fakeHello = Tls.BuildFakeClientHello("www.google.com");
            selfPid = Process.GetCurrentProcess().Id;
        }

        public bool Running
        {
            get { return running; }
        }

        public Strategy Active
        {
            get { return strategy; }
        }

        public int TargetCount
        {
            get { return targets.ProcessCount; }
        }

        public void SetTest(Strategy s)
        {
            test = s;
        }

        public int FailStreak
        {
            get
            {
                lock (flows)
                {
                    Sweep(Stopwatch.GetTimestamp(), false);
                    return failStreak;
                }
            }
        }

        public void ResetHealth()
        {
            lock (flows)
            {
                flows.Clear();
                failStreak = 0;
            }
        }

        public long Succeeded
        {
            get { return Interlocked.Read(ref succeeded); }
        }

        public long Failed
        {
            get { return Interlocked.Read(ref failed); }
        }

        public void AllowSelf(IPAddress ip)
        {
            if (ip == null) return;
            byte[] a = ip.GetAddressBytes();
            string key = Bin.Hex(a, 0, a.Length);
            lock (selfTargets)
            {
                if (selfTargets.Count > 4096) selfTargets.Clear();
                selfTargets.Add(key);
            }
        }

        bool SelfAllowed(byte[] b, Pkt p)
        {
            string key = Bin.Hex(b, p.DstAddr, p.AddrLen);
            lock (selfTargets)
            {
                return selfTargets.Contains(key);
            }
        }

        public int HopTtl(IPAddress ip)
        {
            if (ip == null) return -1;
            byte[] a = ip.GetAddressBytes();
            return LookupHop(Bin.Hex(a, 0, a.Length));
        }

        void Track(byte[] b, Pkt p)
        {
            if (!watchHealth) return;
            string key = Bin.Hex(b, p.DstAddr, p.AddrLen) + ":" + p.DstPort(b) + ":" + p.SrcPort(b);
            long now = Stopwatch.GetTimestamp();
            lock (flows)
            {
                if (flows.Count >= 512) Sweep(now, true);
                if (!flows.ContainsKey(key)) flows[key] = now;
            }
        }

        void Sweep(long now, bool force)
        {
            if (flows.Count == 0) return;
            long limit = now - Stopwatch.Frequency * FlowTimeout;
            List<string> dead = null;
            foreach (KeyValuePair<string, long> kv in flows)
            {
                if (kv.Value > limit) continue;
                if (dead == null) dead = new List<string>();
                dead.Add(kv.Key);
            }
            if (dead != null)
            {
                foreach (string k in dead)
                {
                    flows.Remove(k);
                    failStreak++;
                    Interlocked.Increment(ref failed);
                }
            }
            if (force && flows.Count >= 512) flows.Clear();
        }

        void Outcome(byte[] b, Pkt p, int flags)
        {
            bool reset = (flags & 0x04) != 0;
            bool hello = !reset && p.DataLen > 5 && b[p.Data] == 22 && b[p.Data + 5] == 2;
            if (!reset && !hello) return;
            string key = Bin.Hex(b, p.SrcAddr, p.AddrLen) + ":" + p.SrcPort(b) + ":" + p.DstPort(b);
            lock (flows)
            {
                if (!flows.Remove(key)) return;
                if (hello)
                {
                    failStreak = 0;
                    Interlocked.Increment(ref succeeded);
                }
                else
                {
                    failStreak++;
                    Interlocked.Increment(ref failed);
                }
            }
        }

        public void Start()
        {
            lock (life)
            {
                if (running) return;
                LoadDriver();
                stopping = false;
                main = Open(BuildFilter(), 0, 0);
                Divert.WinDivertSetParam(main, Divert.ParamQueueLength, 8192);
                Divert.WinDivertSetParam(main, Divert.ParamQueueTime, 2000);
                if (testMode || strategy.UsesAutoTtl || watchHealth)
                {
                    try
                    {
                        sniff = Open(watchHealth ? HealthFilter : HopFilter, 0, Divert.FlagSniff | Divert.FlagRecvOnly);
                    }
                    catch (EngineException ex)
                    {
                        sniff = IntPtr.Zero;
                        Log.Write(Lang.F("log.sniff", ex.Message));
                    }
                }
                running = true;
                Spawn(Pump, "eclipse-pump-1");
                Spawn(Pump, "eclipse-pump-2");
                if (sniff != IntPtr.Zero) Spawn(SniffLoop, "eclipse-ttl");
            }
        }

        public void Stop()
        {
            lock (life)
            {
                if (!running) return;
                stopping = true;
                if (main != IntPtr.Zero) Divert.WinDivertShutdown(main, Divert.ShutdownRecv);
                if (sniff != IntPtr.Zero) Divert.WinDivertShutdown(sniff, Divert.ShutdownRecv);
                foreach (Thread t in threads) t.Join(3000);
                threads.Clear();
                running = false;
                if (main != IntPtr.Zero)
                {
                    Divert.WinDivertClose(main);
                    main = IntPtr.Zero;
                }
                if (sniff != IntPtr.Zero)
                {
                    Divert.WinDivertClose(sniff);
                    sniff = IntPtr.Zero;
                }
                doh.Dispose();
            }
        }

        string BuildFilter()
        {
            List<string> parts = new List<string>();
            parts.Add("(tcp and tcp.PayloadLength > 6 and tcp.Payload[0] == 22 and tcp.Payload[1] == 3 and tcp.Payload[5] == 1)");
            if (dnsEnabled) parts.Add("(udp and udp.DstPort == 53)");
            if (blockQuic) parts.Add("(udp and udp.DstPort == 443 and udp.PayloadLength >= 1200 and udp.Payload[0] >= 192 and udp.Payload[0] <= 207)");
            if (voiceGuard) parts.Add("(udp and udp.PayloadLength == 74 and udp.Payload[0] == 0 and udp.Payload[1] == 1 and udp.Payload[2] == 0 and udp.Payload[3] == 70)");
            return "outbound and !loopback and !impostor and (" + string.Join(" or ", parts.ToArray()) + ")";
        }

        static void LoadDriver()
        {
            string dir = Paths.AppDir;
            string dll = Path.Combine(dir, "WinDivert.dll");
            string sys = Path.Combine(dir, Environment.Is64BitOperatingSystem ? "WinDivert64.sys" : "WinDivert32.sys");
            if (!File.Exists(dll) || !File.Exists(sys))
            {
                throw new EngineException(Lang.T("err.files"));
            }
            if (Win32.LoadLibrary(dll) == IntPtr.Zero)
            {
                throw new EngineException(Lang.F("err.dll", Marshal.GetLastWin32Error()));
            }
        }

        static IntPtr Open(string filter, short priority, ulong flags)
        {
            IntPtr h = Divert.WinDivertOpen(filter, 0, priority, flags);
            if (h == IntPtr.Zero || h == new IntPtr(-1))
            {
                int err = Marshal.GetLastWin32Error();
                if (err == 654 && Conflicts.Running().Length == 0 && Shell.Run("sc.exe", "stop WinDivert") == 0)
                {
                    Log.Write(Lang.T("log.olddriver"));
                    Thread.Sleep(500);
                    h = Divert.WinDivertOpen(filter, 0, priority, flags);
                    if (h != IntPtr.Zero && h != new IntPtr(-1)) return h;
                    err = Marshal.GetLastWin32Error();
                }
                throw new EngineException(Describe(err, filter));
            }
            return h;
        }

        static string Describe(int err, string filter)
        {
            switch (err)
            {
                case 2: return Lang.T("err.2");
                case 5: return Lang.T("err.5");
                case 87:
                    IntPtr text;
                    uint pos;
                    if (!Divert.WinDivertHelperCompileFilter(filter, 0, IntPtr.Zero, 0, out text, out pos) && text != IntPtr.Zero)
                    {
                        return Lang.F("err.filter", Marshal.PtrToStringAnsi(text), pos);
                    }
                    return Lang.T("err.87");
                case 577: return Lang.T("err.577");
                case 654: return Lang.T("err.654");
                case 1060: return Lang.T("err.1060");
                case 1072: return Lang.T("err.1072");
                case 1275: return Lang.T("err.1275");
                case 1753: return Lang.T("err.1753");
                default: return Lang.F("err.divert", err);
            }
        }

        void Spawn(ThreadStart body, string name)
        {
            Thread t = new Thread(body);
            t.Name = name;
            t.IsBackground = true;
            t.Priority = ThreadPriority.AboveNormal;
            threads.Add(t);
            t.Start();
        }

        void Warn(string message)
        {
            long now = Stopwatch.GetTimestamp();
            long last = Interlocked.Read(ref lastWarn);
            if (last != 0 && now - last < Stopwatch.Frequency * 30) return;
            Interlocked.Exchange(ref lastWarn, now);
            Log.Write(message);
        }

        void Pump()
        {
            byte[] buf = new byte[BufferSize];
            int errors = 0;
            while (true)
            {
                uint len;
                DivertAddress addr;
                if (!Divert.WinDivertRecv(main, buf, (uint)buf.Length, out len, out addr))
                {
                    int err = Marshal.GetLastWin32Error();
                    if (err == 232 || err == 6 || err == 995 || stopping) break;
                    if (++errors > 50)
                    {
                        Thread.Sleep(10);
                        errors = 0;
                    }
                    continue;
                }
                errors = 0;
                int n = (int)len;
                try
                {
                    Handle(buf, n, addr);
                }
                catch (Exception ex)
                {
                    Warn(Lang.F("log.packet", ex.Message));
                    try
                    {
                        Send(buf, n, ref addr);
                    }
                    catch (Exception)
                    {
                    }
                }
            }
        }

        void SniffLoop()
        {
            byte[] buf = new byte[BufferSize];
            while (true)
            {
                uint len;
                DivertAddress addr;
                if (!Divert.WinDivertRecv(sniff, buf, (uint)buf.Length, out len, out addr))
                {
                    int err = Marshal.GetLastWin32Error();
                    if (err == 232 || err == 6 || err == 995 || stopping) break;
                    Thread.Sleep(5);
                    continue;
                }
                Pkt p;
                if (!Pkt.Parse(buf, (int)len, out p) || p.Proto != 6) continue;
                int flags = buf[p.L4 + 13];
                if ((flags & 0x12) == 0x12)
                {
                    string key = Bin.Hex(buf, p.SrcAddr, p.AddrLen);
                    int ttl = buf[p.TtlOffset];
                    lock (hops)
                    {
                        if (hops.Count > 4096) hops.Clear();
                        hops[key] = ttl;
                    }
                }
                if (watchHealth) Outcome(buf, p, flags);
            }
        }

        void Handle(byte[] b, int n, DivertAddress a)
        {
            Pkt p;
            if (!Pkt.Parse(b, n, out p))
            {
                Send(b, n, ref a);
                return;
            }
            if (p.Proto == 6)
            {
                HandleTcp(b, p, a);
                return;
            }
            int dport = p.DstPort(b);
            if (dnsEnabled && dport == 53)
            {
                HandleDns(b, p, a);
                return;
            }
            if (blockQuic && dport == 443 && p.DataLen >= 1200 && (b[p.Data] & 0xF0) == 0xC0)
            {
                HandleQuic(b, p, a);
                return;
            }
            if (voiceGuard && p.DataLen == 74 && b[p.Data] == 0 && b[p.Data + 1] == 1 && b[p.Data + 2] == 0 && b[p.Data + 3] == 70)
            {
                HandleVoice(b, p, a);
                return;
            }
            Send(b, p.Total, ref a);
        }

        bool IsTarget(int pid)
        {
            Strategy t = test;
            if (t != null) return pid == selfPid;
            return pid > 0 && targets.Match(names.Path(pid));
        }

        void HandleTcp(byte[] b, Pkt p, DivertAddress a)
        {
            if (!Tls.IsClientHello(b, p.Data, p.DataLen))
            {
                Send(b, p.Total, ref a);
                return;
            }
            Interlocked.Increment(ref Stats.Seen);
            Strategy t = test;
            Strategy s = null;
            int pid = owners.Tcp(b, p);
            if (t != null)
            {
                if (pid == selfPid) s = t;
            }
            else if (pid > 0 && targets.Match(names.Path(pid)))
            {
                s = strategy;
            }
            else if (shareSelf && pid == selfPid && SelfAllowed(b, p))
            {
                s = strategy;
            }
            int hostOffset;
            int hostLength;
            bool hasSni = Tls.FindSni(b, p.Data, p.DataLen, out hostOffset, out hostLength);
            if (s == null && t == null && everywhere && hasSni && targets.MatchDomain(Tls.ReadHost(b, p.Data + hostOffset, hostLength)))
            {
                s = strategy;
            }
            if (s == null)
            {
                Send(b, p.Total, ref a);
                return;
            }
            if (t == null) Track(b, p);
            Shape(b, p, a, s, hasSni ? hostOffset : -1, hostLength);
            Interlocked.Increment(ref Stats.Shaped);
        }

        void Shape(byte[] b, Pkt p, DivertAddress a, Strategy s, int hostOffset, int hostLength)
        {
            List<byte[]> fakes = BuildFakes(b, p, s);
            List<byte[]> segments = Split(b, p, s, hostOffset, hostLength);
            bool badSum = (s.Fooling & Fool.BadSum) != 0;
            foreach (byte[] f in fakes) SendBuilt(f, a, p, badSum);
            if (segments.Count == 0)
            {
                Send(b, p.Total, ref a);
                return;
            }
            foreach (byte[] seg in segments) SendBuilt(seg, a, p, false);
        }

        internal static List<byte[]> Split(byte[] b, Pkt p, Strategy s, int hostOffset, int hostLength)
        {
            List<int> cuts = new List<int>();
            foreach (int pos in s.Splits)
            {
                int c;
                if (pos > 0) c = pos;
                else if (hostOffset < 0) continue;
                else if (pos == Strategy.SniMiddle) c = hostOffset + hostLength / 2;
                else c = hostOffset + 1;
                if (c > 0 && c < p.DataLen && !cuts.Contains(c)) cuts.Add(c);
            }
            cuts.Sort();
            List<byte[]> segments = new List<byte[]>();
            if (cuts.Count > 0)
            {
                cuts.Add(p.DataLen);
                int start = 0;
                foreach (int c in cuts)
                {
                    for (int o = start; o < c; o += MaxSegment)
                    {
                        segments.Add(Segment(b, p, o, Math.Min(MaxSegment, c - o)));
                    }
                    start = c;
                }
                if (s.Disorder) segments.Reverse();
            }
            return segments;
        }

        static byte[] Segment(byte[] b, Pkt p, int offset, int length)
        {
            byte[] s = new byte[p.Data + length];
            Buffer.BlockCopy(b, 0, s, 0, p.Data);
            Buffer.BlockCopy(b, p.Data + offset, s, p.Data, length);
            Pkt.SetTotal(s, p.V6, s.Length);
            unchecked
            {
                Bin.W32(s, p.L4 + 4, Bin.U32(b, p.L4 + 4) + (uint)offset);
            }
            return s;
        }

        List<byte[]> BuildFakes(byte[] b, Pkt p, Strategy s)
        {
            List<byte[]> list = new List<byte[]>();
            if (s.Fooling == 0) return list;
            int ttl = 0;
            if ((s.Fooling & Fool.AutoTtl) != 0)
            {
                int auto = AutoTtl(b, p);
                if (auto > 0) ttl = auto;
                else if (auto < 0) ttl = s.FakeTtl;
            }
            else if ((s.Fooling & Fool.Ttl) != 0)
            {
                ttl = s.FakeTtl;
            }
            bool badSeq = (s.Fooling & Fool.BadSeq) != 0;
            bool badSum = (s.Fooling & Fool.BadSum) != 0;
            if (ttl <= 0 && !badSeq && !badSum) return list;
            for (int i = 0; i < s.Repeat; i++)
            {
                byte[] f = new byte[p.Data + fakeHello.Length];
                Buffer.BlockCopy(b, 0, f, 0, p.Data);
                Buffer.BlockCopy(fakeHello, 0, f, p.Data, fakeHello.Length);
                Pkt.SetTotal(f, p.V6, f.Length);
                if (ttl > 0) f[p.TtlOffset] = (byte)ttl;
                if (badSeq)
                {
                    unchecked
                    {
                        Bin.W32(f, p.L4 + 4, Bin.U32(f, p.L4 + 4) - 10000u);
                        Bin.W32(f, p.L4 + 8, Bin.U32(f, p.L4 + 8) - 66000u);
                    }
                }
                list.Add(f);
            }
            return list;
        }

        int LookupHop(string key)
        {
            lock (hops)
            {
                int v;
                return hops.TryGetValue(key, out v) ? v : -1;
            }
        }

        int AutoTtl(byte[] b, Pkt p)
        {
            string key = Bin.Hex(b, p.DstAddr, p.AddrLen);
            int observed = LookupHop(key);
            if (observed < 0 && sniff != IntPtr.Zero)
            {
                long deadline = Stopwatch.GetTimestamp() + Stopwatch.Frequency / 400;
                while (observed < 0 && Stopwatch.GetTimestamp() < deadline)
                {
                    Thread.SpinWait(200);
                    Thread.Yield();
                    observed = LookupHop(key);
                }
            }
            if (observed < 0) return -1;
            return FakeTtlFor(observed);
        }

        public static int FakeTtlFor(int observed)
        {
            int initial = observed <= 64 ? 64 : observed <= 128 ? 128 : 255;
            int distance = initial - observed;
            if (distance < 3) return 0;
            int ttl = distance - 4;
            if (ttl < 4 && distance <= 9) ttl = distance - 1 - (3 * distance) / 10;
            if (ttl < 2) return 0;
            if (ttl > 10) ttl = 10;
            return ttl;
        }

        void HandleQuic(byte[] b, Pkt p, DivertAddress a)
        {
            if (IsTarget(owners.Udp(b, p)))
            {
                Interlocked.Increment(ref Stats.Quic);
                return;
            }
            Send(b, p.Total, ref a);
        }

        void HandleVoice(byte[] b, Pkt p, DivertAddress a)
        {
            if (IsTarget(owners.Udp(b, p)))
            {
                for (int i = 0; i < 2; i++)
                {
                    byte[] f = new byte[p.Data + voiceFake.Length];
                    Buffer.BlockCopy(b, 0, f, 0, p.Data);
                    Buffer.BlockCopy(voiceFake, 0, f, p.Data, voiceFake.Length);
                    Pkt.SetTotal(f, p.V6, f.Length);
                    Bin.W16(f, p.L4 + 4, 8 + voiceFake.Length);
                    SendBuilt(f, a, p, false);
                }
                Interlocked.Increment(ref Stats.Voice);
            }
            Send(b, p.Total, ref a);
        }

        void HandleDns(byte[] b, Pkt p, DivertAddress a)
        {
            string name;
            int qtype;
            int qclass;
            if (!DnsMsg.ParseQuery(b, p.Data, p.DataLen, out name, out qtype, out qclass) || (!dnsAll && !targets.MatchDomain(name)))
            {
                Send(b, p.Total, ref a);
                return;
            }
            int id = Bin.U16(b, p.Data);
            string key = name + "/" + qtype + "/" + qclass;
            byte[] hit = cache.Get(key);
            if (hit != null)
            {
                Reply(b, p, a, hit, id);
                Interlocked.Increment(ref Stats.Dns);
                return;
            }
            PendingDns item = new PendingDns();
            item.Packet = new byte[p.Total];
            Buffer.BlockCopy(b, 0, item.Packet, 0, p.Total);
            item.Info = p;
            item.Addr = a;
            item.Id = id;
            bool first;
            lock (pending)
            {
                List<PendingDns> list;
                first = !pending.TryGetValue(key, out list);
                if (first)
                {
                    list = new List<PendingDns>();
                    pending[key] = list;
                }
                list.Add(item);
            }
            if (!first) return;
            byte[] query = new byte[p.DataLen];
            Buffer.BlockCopy(b, p.Data, query, 0, p.DataLen);
            query[0] = 0;
            query[1] = 0;
            ThreadPool.QueueUserWorkItem(delegate { Resolve(key, query); });
        }

        void Resolve(string key, byte[] query)
        {
            byte[] response = null;
            try
            {
                response = doh.Query(query, 3000);
            }
            catch (Exception)
            {
                response = null;
            }
            if (response != null && (response.Length < 12 || (response[2] & 0x80) == 0 || response.Length > 1400)) response = null;
            if (response != null) cache.Put(key, response, DnsMsg.MinTtl(response));
            else Warn(Lang.T("log.dohfail"));
            List<PendingDns> list;
            lock (pending)
            {
                pending.TryGetValue(key, out list);
                pending.Remove(key);
            }
            if (list == null || !running || stopping) return;
            foreach (PendingDns item in list)
            {
                try
                {
                    if (response != null)
                    {
                        Reply(item.Packet, item.Info, item.Addr, response, item.Id);
                        Interlocked.Increment(ref Stats.Dns);
                    }
                    else
                    {
                        DivertAddress x = item.Addr;
                        Send(item.Packet, item.Packet.Length, ref x);
                    }
                }
                catch (Exception)
                {
                }
            }
        }

        void Reply(byte[] q, Pkt p, DivertAddress a, byte[] dns, int id)
        {
            byte[] r = BuildReply(q, p, dns, id);
            DivertAddress x = a;
            x.Outbound = false;
            x.Impostor = false;
            Divert.WinDivertHelperCalcChecksums(r, (uint)r.Length, ref x, 0);
            uint sent;
            IntPtr h = main;
            if (h != IntPtr.Zero) Divert.WinDivertSend(h, r, (uint)r.Length, out sent, ref x);
        }

        internal static byte[] BuildReply(byte[] q, Pkt p, byte[] dns, int id)
        {
            int ip = p.V6 ? 40 : 20;
            byte[] r = new byte[ip + 8 + dns.Length];
            if (p.V6)
            {
                r[0] = 0x60;
                Bin.W16(r, 4, 8 + dns.Length);
                r[6] = 17;
                r[7] = 64;
                Buffer.BlockCopy(q, 24, r, 8, 16);
                Buffer.BlockCopy(q, 8, r, 24, 16);
            }
            else
            {
                r[0] = 0x45;
                Bin.W16(r, 2, r.Length);
                Bin.W16(r, 6, 0x4000);
                r[8] = 64;
                r[9] = 17;
                Buffer.BlockCopy(q, 16, r, 12, 4);
                Buffer.BlockCopy(q, 12, r, 16, 4);
            }
            Bin.W16(r, ip, Bin.U16(q, p.L4 + 2));
            Bin.W16(r, ip + 2, Bin.U16(q, p.L4));
            Bin.W16(r, ip + 4, 8 + dns.Length);
            Buffer.BlockCopy(dns, 0, r, ip + 8, dns.Length);
            Bin.W16(r, ip + 8, id);
            return r;
        }

        void Send(byte[] b, int n, ref DivertAddress a)
        {
            uint sent;
            IntPtr h = main;
            if (h != IntPtr.Zero) Divert.WinDivertSend(h, b, (uint)n, out sent, ref a);
        }

        void SendBuilt(byte[] packet, DivertAddress a, Pkt p, bool badSum)
        {
            Divert.WinDivertHelperCalcChecksums(packet, (uint)packet.Length, ref a, 0);
            if (badSum)
            {
                int o = p.L4 + 16;
                Bin.W16(packet, o, (Bin.U16(packet, o) - 1) & 0xFFFF);
            }
            uint sent;
            IntPtr h = main;
            if (h != IntPtr.Zero) Divert.WinDivertSend(h, packet, (uint)packet.Length, out sent, ref a);
        }
    }
}
