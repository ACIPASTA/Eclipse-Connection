using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace EclipseConnection
{
    internal sealed class EngineStats
    {
        public long Seen;
        public long Shaped;
        public long Dns;
        public long Quic;
        public long Voice;
        public long Resets;
    }

    internal sealed class Outgoing
    {
        public byte[] Data;
        public bool Fake;
        public bool BadSum;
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
        const int AssumedHop = 3;
        const int AddressLimit = 4096;
        const int AnswerLimit = 1400;
        const int ListedWait = 3000;
        const int OtherWait = 2000;
        const string HealthFilter = "!loopback and tcp and ((inbound and ((tcp.Syn and tcp.Ack) or tcp.Rst or (tcp.PayloadLength > 6 and tcp.Payload[5] == 2 and (tcp.Payload[0] == 22 or tcp.Payload[0] == 21)))) or (outbound and tcp.PayloadLength == 7 and tcp.Payload[0] == 21 and tcp.Payload[5] == 2))";
        const string HopFilter = "inbound and !loopback and tcp.Syn and tcp.Ack";
        internal const string GuardFilter = "inbound and !loopback and !impostor and tcp.Rst and (tcp.SrcPort == 443 or tcp.SrcPort == 80)";
        const short GuardPriority = -500;
        const int ForgedTtlGap = 3;
        const int ResetHold = 1500;

        sealed class PendingDns
        {
            public byte[] Packet;
            public Pkt Info;
            public DivertAddress Addr;
        }

        sealed class Mode
        {
            public readonly string Kind;
            public readonly int Hop;
            public readonly Strategy Full;
            public readonly bool Wide;

            public Mode(string kind, Strategy strategy)
            {
                Kind = Soft.Clean(kind);
                Hop = Soft.Hop(Kind);
                Full = strategy.Under(Hop);
                Wide = Hop > 0 && (strategy.UsesAutoTtl || Full != strategy);
            }
        }

        sealed class Probe
        {
            public Strategy Strategy;
            public int Hop;
            public volatile bool Disturbed;
        }

        readonly Strategy strategy;
        readonly Targets targets;
        readonly bool dnsEnabled;
        readonly bool dnsAll;
        readonly bool blockQuic;
        readonly bool voiceGuard;
        readonly bool everywhere;
        readonly bool gentle;
        readonly bool testMode;
        readonly bool shareSelf;
        readonly bool guardResets;
        readonly HashSet<string> selfTargets = new HashSet<string>(StringComparer.Ordinal);
        readonly HashSet<string> marked = new HashSet<string>(StringComparer.Ordinal);
        readonly Dictionary<int, Probe> probes = new Dictionary<int, Probe>();
        readonly SiteMemory sites = new SiteMemory();
        readonly FlowTable flows;
        readonly QuicNames quic = new QuicNames();
        readonly DohClient doh;
        readonly DnsCache cache = new DnsCache();
        readonly Owners owners = new Owners();
        readonly ProcessNames names = new ProcessNames();
        readonly Dictionary<string, int> hops = new Dictionary<string, int>(StringComparer.Ordinal);
        readonly Dictionary<string, List<PendingDns>> pending = new Dictionary<string, List<PendingDns>>(StringComparer.Ordinal);
        readonly byte[] fakeHello;
        readonly byte[] fakeRequest;
        readonly Random noise = new Random();
        readonly byte[] voiceFake = new byte[64];
        readonly int selfPid;
        readonly List<Thread> threads = new List<Thread>();
        readonly object life = new object();
        IntPtr main = IntPtr.Zero;
        IntPtr sniff = IntPtr.Zero;
        IntPtr guard = IntPtr.Zero;
        volatile bool running;
        volatile bool stopping;
        volatile Mode mode;
        volatile HashSet<string> localSuffixes;
        long lastWarn;

        public readonly EngineStats Stats = new EngineStats();

        public Engine(AppConfig cfg, bool testMode)
        {
            this.testMode = testMode;
            guardResets = cfg.ResetGuard;
            gentle = cfg.Gentle;
            strategy = Strategy.Find(cfg.Strategy, cfg);
            targets = new Targets(testMode ? null : cfg.Targets);
            flows = new FlowTable(sites);
            if (!testMode)
            {
                dnsEnabled = cfg.DnsEnabled;
                dnsAll = cfg.DnsAll;
                blockQuic = cfg.BlockQuic;
                voiceGuard = cfg.VoiceGuard;
                everywhere = cfg.Everywhere;
                shareSelf = cfg.LanShare;
            }
            SetSoft(cfg.Soft);
            doh = new DohClient(cfg.Dns);
            fakeHello = Tls.BuildFakeClientHello("www.google.com");
            fakeRequest = Http.BuildFakeRequest("www.google.com");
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

        public string SoftKind
        {
            get { return mode.Kind; }
        }

        public void SetSoft(string kind)
        {
            Mode m = new Mode(gentle ? kind : Soft.Full, strategy);
            mode = m;
            sites.Reset(Soft.Passes(m.Kind), m.Wide);
        }

        public void SetNear(string provider)
        {
            doh.SetNear(provider);
        }

        public void NetworkChanged()
        {
            doh.Reset();
            cache.Clear();
            sites.Clear();
            if (dnsAll) localSuffixes = LocalNames.Suffixes();
            if (dnsEnabled) doh.Warm();
        }

        public void Assign(int port, Strategy s, int hop)
        {
            Probe probe = new Probe();
            probe.Strategy = s.Under(hop);
            probe.Hop = hop;
            lock (probes) probes[port] = probe;
        }

        public void Release(int port)
        {
            lock (probes) probes.Remove(port);
        }

        Probe FindProbe(int port)
        {
            lock (probes)
            {
                Probe probe;
                return probes.TryGetValue(port, out probe) ? probe : null;
            }
        }

        public bool Disturbed(int port)
        {
            Probe probe = FindProbe(port);
            return probe != null && probe.Disturbed;
        }

        public int FailStreak
        {
            get { return flows.FailStreak; }
        }

        public void ResetHealth()
        {
            flows.ResetHealth();
        }

        public long Succeeded
        {
            get { return flows.Succeeded; }
        }

        public long Failed
        {
            get { return flows.Failed; }
        }

        static void Remember(HashSet<string> set, string address)
        {
            lock (set)
            {
                if (set.Count >= AddressLimit) set.Clear();
                set.Add(address);
            }
        }

        static bool Known(HashSet<string> set, string address)
        {
            lock (set) return set.Contains(address);
        }

        static string HexOf(IPAddress ip)
        {
            byte[] a = ip.GetAddressBytes();
            return Bin.Hex(a, 0, a.Length);
        }

        public void Mark(IPAddress ip)
        {
            if (ip != null) Remember(marked, HexOf(ip));
        }

        public void AllowSelf(IPAddress ip)
        {
            if (ip == null) return;
            Remember(selfTargets, HexOf(ip));
            Mark(ip);
        }

        public int HopTtl(IPAddress ip)
        {
            return ip == null ? -1 : LookupHop(HexOf(ip));
        }

        static string FlowKey(byte[] b, Pkt p, bool outbound)
        {
            return outbound
                ? Bin.Hex(b, p.DstAddr, p.AddrLen) + ":" + p.DstPort(b) + ":" + p.SrcPort(b)
                : Bin.Hex(b, p.SrcAddr, p.AddrLen) + ":" + p.SrcPort(b) + ":" + p.DstPort(b);
        }

        internal static bool ForgedReset(int ttl, int known)
        {
            return known > 0 && Math.Abs(ttl - known) > ForgedTtlGap;
        }

        bool Forged(byte[] b, Pkt p)
        {
            return guard != IntPtr.Zero && ForgedReset(b[p.TtlOffset], LookupHop(Bin.Hex(b, p.SrcAddr, p.AddrLen)));
        }

        static int FatalAlert(byte[] b, Pkt p)
        {
            if (p.DataLen < 7 || b[p.Data] != 21 || Bin.U16(b, p.Data + 3) != 2 || b[p.Data + 5] != 2) return -1;
            return b[p.Data + 6];
        }

        internal static bool Mangled(byte[] b, Pkt p)
        {
            int code = FatalAlert(b, p);
            return code == 10 || code == 20 || code == 47 || code == 50 || code == 51;
        }

        void Outcome(byte[] b, Pkt p, int flags)
        {
            string key = FlowKey(b, p, false);
            if ((flags & 0x04) != 0)
            {
                if (!Forged(b, p)) flows.Refuse(key, false);
            }
            else if (FatalAlert(b, p) >= 0)
            {
                flows.Refuse(key, true);
            }
            else if (p.DataLen > 6 && b[p.Data] == 22 && b[p.Data + 5] == 2)
            {
                flows.Answer(key);
            }
        }

        public void Start()
        {
            lock (life)
            {
                if (running) return;
                LoadDriver();
                stopping = false;
                if (dnsAll) localSuffixes = LocalNames.Suffixes();
                main = Open(BuildFilter(), 0, 0);
                Divert.WinDivertSetParam(main, Divert.ParamQueueLength, 8192);
                Divert.WinDivertSetParam(main, Divert.ParamQueueTime, 2000);
                try
                {
                    sniff = Open(testMode ? HopFilter : HealthFilter, 0, Divert.FlagSniff | Divert.FlagRecvOnly);
                }
                catch (EngineException ex)
                {
                    sniff = IntPtr.Zero;
                    Log.Write(Lang.F("log.sniff", ex.Message));
                }
                if (guardResets && sniff != IntPtr.Zero)
                {
                    try
                    {
                        guard = Open(GuardFilter, GuardPriority, 0);
                    }
                    catch (EngineException ex)
                    {
                        guard = IntPtr.Zero;
                        Log.Write(Lang.F("log.guard", ex.Message));
                    }
                }
                running = true;
                Spawn(Pump, "eclipse-pump-1");
                Spawn(Pump, "eclipse-pump-2");
                if (sniff != IntPtr.Zero) Spawn(SniffLoop, "eclipse-ttl");
                if (guard != IntPtr.Zero) Spawn(GuardLoop, "eclipse-guard");
                if (dnsEnabled) doh.Warm();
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
                if (guard != IntPtr.Zero) Divert.WinDivertShutdown(guard, Divert.ShutdownRecv);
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
                if (guard != IntPtr.Zero)
                {
                    Divert.WinDivertClose(guard);
                    guard = IntPtr.Zero;
                }
                doh.Dispose();
            }
        }

        string BuildFilter()
        {
            return BuildFilter(dnsEnabled, blockQuic, voiceGuard);
        }

        internal static string BuildFilter(bool dnsEnabled, bool blockQuic, bool voiceGuard)
        {
            List<string> parts = new List<string>();
            parts.Add("(tcp and tcp.PayloadLength > 6 and tcp.Payload[0] == 22 and tcp.Payload[1] == 3 and tcp.Payload[5] == 1)");
            parts.Add("(tcp and tcp.DstPort == 80 and tcp.PayloadLength > 16 and (tcp.Payload32[0] == 0x47455420 or tcp.Payload32[0] == 0x504F5354 or tcp.Payload32[0] == 0x48454144))");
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

        static int TryOpen(string filter, short priority, ulong flags, out IntPtr h)
        {
            h = Divert.WinDivertOpen(filter, 0, priority, flags);
            int err = Marshal.GetLastWin32Error();
            if (h != IntPtr.Zero && h != new IntPtr(-1)) return 0;
            return err == 0 ? -1 : err;
        }

        static IntPtr Open(string filter, short priority, ulong flags)
        {
            IntPtr h;
            int err = TryOpen(filter, priority, flags, out h);
            if (err == 0) return h;
            bool alone = Conflicts.Running().Length == 0;
            if (err == 654 && alone && Shell.Run("sc.exe", "stop WinDivert") == 0)
            {
                Log.Write(Lang.T("log.olddriver"));
                Thread.Sleep(500);
                err = TryOpen(filter, priority, flags, out h);
            }
            if (alone && DriverEntry.Stuck(err))
            {
                IntPtr late = IntPtr.Zero;
                err = DriverEntry.Revive(err, DriverEntry.Read, DriverEntry.Remove, delegate { return TryOpen(filter, priority, flags, out late); }, Thread.Sleep);
                h = late;
            }
            if (err != 0) throw new EngineException(Describe(err, filter));
            return h;
        }

        static string Describe(int err, string filter)
        {
            if ((err == 577 || err == 1275) && DriverPolicy.State() == DriverPolicy.Enforced) return Lang.F("err.policy", err);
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
                case 1058: return Lang.T("err.1058");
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
                if (addr.Outbound)
                {
                    if (Mangled(buf, p)) flows.Refuse(FlowKey(buf, p, true), true);
                    continue;
                }
                int flags = buf[p.L4 + 13];
                if ((flags & 0x12) == 0x12)
                {
                    string key = Bin.Hex(buf, p.SrcAddr, p.AddrLen);
                    lock (hops)
                    {
                        if (hops.Count > AddressLimit) hops.Clear();
                        hops[key] = buf[p.TtlOffset];
                    }
                }
                if (!testMode) Outcome(buf, p, flags);
            }
        }

        void GuardLoop()
        {
            byte[] buf = new byte[BufferSize];
            while (true)
            {
                uint len;
                DivertAddress addr;
                if (!Divert.WinDivertRecv(guard, buf, (uint)buf.Length, out len, out addr))
                {
                    int err = Marshal.GetLastWin32Error();
                    if (err == 232 || err == 6 || err == 995 || stopping) break;
                    Thread.Sleep(5);
                    continue;
                }
                if (Held(buf, (int)len, addr)) continue;
                uint sent;
                Divert.WinDivertSend(guard, buf, len, out sent, ref addr);
            }
        }

        bool Held(byte[] b, int n, DivertAddress a)
        {
            Pkt p;
            if (!Pkt.Parse(b, n, out p) || p.Proto != 6 || (b[p.L4 + 13] & 0x04) == 0 || !Forged(b, p)) return false;
            string key = FlowKey(b, p, false);
            if (!flows.Waiting(key)) return false;
            Interlocked.Increment(ref Stats.Resets);
            Probe probe = FindProbe(p.DstPort(b));
            if (probe != null) probe.Disturbed = true;
            if (!flows.Suspect(key)) return true;
            byte[] copy = new byte[n];
            Buffer.BlockCopy(b, 0, copy, 0, n);
            Task work = HandBack(key, copy, a);
            return true;
        }

        async Task HandBack(string key, byte[] packet, DivertAddress a)
        {
            await Task.Delay(ResetHold).ConfigureAwait(false);
            if (!running || stopping || !flows.Refuse(key, false)) return;
            uint sent;
            IntPtr h = guard;
            if (h != IntPtr.Zero) Divert.WinDivertSend(h, packet, (uint)packet.Length, out sent, ref a);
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
            return pid > 0 && targets.Match(names.Path(pid));
        }

        void HandleTcp(byte[] b, Pkt p, DivertAddress a)
        {
            bool tls = Tls.IsClientHello(b, p.Data, p.DataLen);
            if (!tls && !Http.IsRequest(b, p.Data, p.DataLen))
            {
                Send(b, p.Total, ref a);
                return;
            }
            Interlocked.Increment(ref Stats.Seen);
            int hostOffset;
            int hostLength;
            bool named = tls ? Tls.FindSni(b, p.Data, p.DataLen, out hostOffset, out hostLength) : Http.FindHost(b, p.Data, p.DataLen, out hostOffset, out hostLength);
            int pid = owners.Tcp(b, p);
            Probe probe = pid == selfPid ? FindProbe(p.SrcPort(b)) : null;
            Strategy s;
            int hop;
            if (probe != null)
            {
                s = probe.Strategy;
                hop = probe.Hop;
                if (s != Strategy.Raw) flows.Watch(FlowKey(b, p, true));
            }
            else
            {
                s = Choose(b, p, pid, tls, named ? Tls.ReadHost(b, p.Data + hostOffset, hostLength) : null, out hop);
            }
            if (s == Strategy.Raw)
            {
                Send(b, p.Total, ref a);
                return;
            }
            Shape(b, p, a, s, hop, named ? hostOffset : -1, hostLength, tls ? fakeHello : fakeRequest);
            Interlocked.Increment(ref Stats.Shaped);
        }

        Strategy Choose(byte[] b, Pkt p, int pid, bool tls, string host, out int hop)
        {
            Mode m = mode;
            hop = m.Hop;
            string address = Bin.Hex(b, p.DstAddr, p.AddrLen);
            bool wanted = host != null ? targets.MatchDomain(host) : Known(marked, address);
            if (wanted && host != null) Remember(marked, address);
            bool member = IsTarget(pid) || (shareSelf && pid == selfPid && Known(selfTargets, address));
            if (!member && !(everywhere && wanted)) return Strategy.Raw;
            string key = FlowKey(b, p, true);
            SiteLevel level = wanted ? SiteLevel.Full : SiteLevel.Soft;
            if (tls) level = flows.Open(key, Bin.U32(b, p.L4 + 4), host ?? address, wanted);
            else flows.Watch(key);
            if (level == SiteLevel.Raw) return Strategy.Raw;
            if (level == SiteLevel.Soft) return Lighter(b, p, m);
            if (level == SiteLevel.Full) return m.Full;
            hop = 0;
            return strategy;
        }

        Strategy Lighter(byte[] b, Pkt p, Mode m)
        {
            if (!Soft.Passes(m.Kind)) return m.Full;
            if (m.Kind == Soft.Split) return Strategy.Cut;
            if (m.Kind == Soft.Reverse) return Strategy.Swap;
            return Strategy.Low(SoftTtl(Observed(b, p), m.Hop > 0 ? m.Hop : AssumedHop));
        }

        void Shape(byte[] b, Pkt p, DivertAddress a, Strategy s, int hop, int hostOffset, int hostLength, byte[] decoy)
        {
            int auto = 0;
            if (s.UsesAutoTtl)
            {
                int observed = Observed(b, p);
                if (hop > 0) auto = SoftTtl(observed, hop);
                else auto = observed < 0 ? -1 : FakeTtlFor(observed);
            }
            List<Outgoing> plan = Plan(b, p, s, hostOffset, hostLength, auto, decoy, noise);
            bool original = true;
            foreach (Outgoing o in plan)
            {
                SendBuilt(o.Data, a, p, o.BadSum);
                if (!o.Fake) original = false;
            }
            if (original) Send(b, p.Total, ref a);
        }

        internal static List<Outgoing> Plan(byte[] b, Pkt p, Strategy s, int hostOffset, int hostLength, int auto, byte[] decoy, Random rnd)
        {
            List<Outgoing> plan = new List<Outgoing>();
            int ttl = 0;
            if ((s.Fooling & Fool.AutoTtl) != 0)
            {
                if (auto > 0) ttl = auto;
                else if (auto < 0) ttl = s.FakeTtl;
            }
            else if ((s.Fooling & Fool.Ttl) != 0)
            {
                ttl = s.FakeTtl;
            }
            bool fooled = ttl > 0 || (s.Fooling & Fool.Standalone) != 0;
            if (fooled && s.Mask && hostOffset >= 0 && hostLength > 0)
            {
                PlanMask(plan, b, p, s, hostOffset, hostLength, ttl, rnd);
                return plan;
            }
            List<int[]> parts = Parts(p.DataLen, s, hostOffset, hostLength, decoy.Length);
            byte[] twin = fooled && (s.Mirror || s.Wrap) ? Tls.Mirror(b, p.Data, p.DataLen, hostOffset, hostLength, rnd) : null;
            if (fooled && !s.Wrap)
            {
                byte[] body = twin != null && hostOffset >= 0 ? twin : decoy;
                for (int i = 0; i < s.Repeat; i++) plan.Add(Fake(b, p, body, 0, body.Length, ttl, s.Fooling));
            }
            for (int i = 0; i < parts.Count; i++)
            {
                int offset = parts[i][0];
                int length = parts[i][1];
                bool wrap = fooled && s.Wrap;
                if (wrap)
                {
                    for (int k = 0; k < s.Repeat; k++) plan.Add(Fake(b, p, twin, offset, length, ttl, s.Fooling));
                }
                Outgoing real = new Outgoing();
                real.Data = s.Overlap && offset == 0 ? Overlapped(b, p, length, decoy) : Segment(b, p, offset, length);
                plan.Add(real);
                if (wrap) plan.Add(Fake(b, p, twin, offset, length, ttl, s.Fooling));
            }
            return plan;
        }

        static void PlanMask(List<Outgoing> plan, byte[] b, Pkt p, Strategy s, int hostOffset, int hostLength, int ttl, Random rnd)
        {
            byte[] twin = Tls.Mirror(b, p.Data, p.DataLen, hostOffset, hostLength, rnd);
            int middle = hostOffset + hostLength / 2;
            int end = hostOffset + hostLength;
            AddReal(plan, b, p, 0, hostOffset);
            for (int i = 0; i < s.Repeat; i++) plan.Add(Fake(b, p, twin, hostOffset, hostLength, ttl, s.Fooling));
            AddReal(plan, b, p, s.Disorder ? middle : hostOffset, s.Disorder ? end : middle);
            AddReal(plan, b, p, s.Disorder ? hostOffset : middle, s.Disorder ? middle : end);
            plan.Add(Fake(b, p, twin, hostOffset, hostLength, ttl, s.Fooling));
            AddReal(plan, b, p, end, p.DataLen);
        }

        static void AddReal(List<Outgoing> plan, byte[] b, Pkt p, int from, int to)
        {
            for (int o = from; o < to; o += MaxSegment)
            {
                Outgoing real = new Outgoing();
                real.Data = Segment(b, p, o, Math.Min(MaxSegment, to - o));
                plan.Add(real);
            }
        }

        internal static List<int[]> Parts(int dataLen, Strategy s, int hostOffset, int hostLength, int overlap)
        {
            List<int> cuts = new List<int>();
            foreach (int pos in s.Splits)
            {
                int c;
                if (pos > 0) c = pos;
                else if (hostOffset < 0) c = dataLen * (pos == Strategy.SniStart ? 1 : pos == Strategy.SniMiddle ? 2 : 3) / 4;
                else if (pos == Strategy.SniMiddle) c = hostOffset + hostLength / 2;
                else if (pos == Strategy.SniEnd) c = hostOffset + hostLength - 1;
                else c = hostOffset + 1;
                if (c > 0 && c < dataLen && !cuts.Contains(c)) cuts.Add(c);
            }
            cuts.Sort();
            List<int[]> parts = new List<int[]>();
            if (cuts.Count == 0 && !s.Overlap && !s.Wrap) return parts;
            cuts.Add(dataLen);
            int start = 0;
            foreach (int c in cuts)
            {
                int o = start;
                while (o < c)
                {
                    int room = s.Overlap && o == 0 ? Math.Max(1, MaxSegment - overlap) : MaxSegment;
                    int n = Math.Min(room, c - o);
                    parts.Add(new int[] { o, n });
                    o += n;
                }
                start = c;
            }
            if (s.Disorder) parts.Reverse();
            return parts;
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

        static byte[] Overlapped(byte[] b, Pkt p, int length, byte[] decoy)
        {
            byte[] s = new byte[p.Data + decoy.Length + length];
            Buffer.BlockCopy(b, 0, s, 0, p.Data);
            Buffer.BlockCopy(decoy, 0, s, p.Data, decoy.Length);
            Buffer.BlockCopy(b, p.Data, s, p.Data + decoy.Length, length);
            Pkt.SetTotal(s, p.V6, s.Length);
            unchecked
            {
                Bin.W32(s, p.L4 + 4, Bin.U32(b, p.L4 + 4) - (uint)decoy.Length);
            }
            return s;
        }

        static Outgoing Fake(byte[] b, Pkt p, byte[] body, int offset, int length, int ttl, int fooling)
        {
            bool signed = (fooling & Fool.Md5) != 0 && p.Data - p.L4 <= 40;
            int data = p.Data + (signed ? 20 : 0);
            length = Math.Max(1, Math.Min(length, Math.Max(p.Total, p.Data + 517) - data));
            byte[] f = new byte[data + length];
            Buffer.BlockCopy(b, 0, f, 0, p.Data);
            if (signed)
            {
                f[p.Data] = 19;
                f[p.Data + 1] = 18;
                Buffer.BlockCopy(body, Math.Max(0, Math.Min(11, body.Length - 16)), f, p.Data + 2, Math.Min(16, body.Length));
                f[p.Data + 18] = 1;
                f[p.Data + 19] = 1;
                f[p.L4 + 12] = (byte)((f[p.L4 + 12] & 0x0F) | ((data - p.L4) / 4 << 4));
            }
            Buffer.BlockCopy(body, offset, f, data, length);
            Pkt.SetTotal(f, p.V6, f.Length);
            if (ttl > 0) f[p.TtlOffset] = (byte)ttl;
            unchecked
            {
                uint seq = Bin.U32(b, p.L4 + 4) + (uint)offset;
                if ((fooling & Fool.BadSeq) != 0)
                {
                    seq -= 10000u;
                    Bin.W32(f, p.L4 + 8, Bin.U32(f, p.L4 + 8) - 66000u);
                }
                Bin.W32(f, p.L4 + 4, seq);
            }
            if ((fooling & Fool.NoAck) != 0) f[p.L4 + 13] = (byte)(f[p.L4 + 13] & ~0x10);
            Outgoing o = new Outgoing();
            o.Data = f;
            o.Fake = true;
            o.BadSum = (fooling & Fool.BadSum) != 0;
            return o;
        }

        int LookupHop(string key)
        {
            lock (hops)
            {
                int v;
                return hops.TryGetValue(key, out v) ? v : -1;
            }
        }

        int Observed(byte[] b, Pkt p)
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
            return observed;
        }

        static int Distance(int observed)
        {
            return (observed <= 64 ? 64 : observed <= 128 ? 128 : 255) - observed;
        }

        public static int FakeTtlFor(int observed)
        {
            int distance = Distance(observed);
            if (distance < 3) return 0;
            int ttl = distance - 4;
            if (ttl < 4 && distance <= 9) ttl = distance - 1 - (3 * distance) / 10;
            if (ttl < 2) return 0;
            if (ttl > 10) ttl = 10;
            return ttl;
        }

        internal static int SoftTtl(int observed, int hop)
        {
            if (observed < 0) return hop;
            int distance = Distance(observed);
            if (distance < hop) return 0;
            return hop + 1 <= distance - 3 ? hop + 1 : hop;
        }

        static bool Hard(SiteLevel level)
        {
            return level == SiteLevel.Full || level == SiteLevel.Wide;
        }

        bool Refused(byte[] b, Pkt p, string path, bool member)
        {
            if (member && targets.Closed(path)) return true;
            string address = Bin.Hex(b, p.DstAddr, p.AddrLen);
            bool partial;
            string host = quic.Read(address + ":" + p.SrcPort(b), b, p.Data, p.DataLen, out partial);
            if (partial) return false;
            if (host == null) return Known(marked, address);
            if (!targets.MatchDomain(host)) return member && Hard(sites.Level(host, false));
            Remember(marked, address);
            return true;
        }

        void HandleQuic(byte[] b, Pkt p, DivertAddress a)
        {
            int pid = owners.Udp(b, p);
            string path = pid > 0 ? names.Path(pid) : "";
            bool member = targets.Match(path);
            if ((member || everywhere) && Refused(b, p, path, member))
            {
                Interlocked.Increment(ref Stats.Quic);
                Inject(BuildUnreachable(b, p), a);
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
            if (!DnsMsg.ParseQuery(b, p.Data, p.DataLen, out name, out qtype, out qclass))
            {
                Send(b, p.Total, ref a);
                return;
            }
            bool listed = targets.MatchDomain(name);
            if (!listed && (!dnsAll || LocalNames.Match(name, localSuffixes)))
            {
                Send(b, p.Total, ref a);
                return;
            }
            string key = name + "/" + qtype + "/" + qclass;
            byte[] hit = cache.Get(key);
            if (hit != null)
            {
                Reply(b, p, a, hit);
                Interlocked.Increment(ref Stats.Dns);
                return;
            }
            if (!listed && !doh.Ready())
            {
                Send(b, p.Total, ref a);
                return;
            }
            PendingDns item = new PendingDns();
            item.Packet = new byte[p.Total];
            Buffer.BlockCopy(b, 0, item.Packet, 0, p.Total);
            item.Info = p;
            item.Addr = a;
            lock (pending)
            {
                List<PendingDns> list;
                if (pending.TryGetValue(key, out list))
                {
                    list.Add(item);
                    return;
                }
                list = new List<PendingDns>();
                list.Add(item);
                pending[key] = list;
            }
            byte[] query = Slice(b, p);
            Bin.W16(query, 0, 0);
            Task work = Task.Run(delegate { return Resolve(key, query, listed); });
        }

        static byte[] Slice(byte[] b, Pkt p)
        {
            byte[] data = new byte[p.DataLen];
            Buffer.BlockCopy(b, p.Data, data, 0, p.DataLen);
            return data;
        }

        async Task Resolve(string key, byte[] query, bool listed)
        {
            byte[] response = null;
            try
            {
                response = await doh.ResolveAsync(query, listed ? ListedWait : OtherWait, listed).ConfigureAwait(false);
            }
            catch (Exception)
            {
            }
            if (DnsMsg.Good(response))
            {
                cache.Put(key, response, DnsMsg.KeepSeconds(response));
                if (listed) MarkAll(response);
            }
            else
            {
                response = cache.Stale(key);
                if (response == null) Warn(Lang.T("log.dohfail"));
            }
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
                        Reply(item.Packet, item.Info, item.Addr, response);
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

        void MarkAll(byte[] response)
        {
            foreach (IPAddress ip in DnsMsg.Addresses(response, 1)) Mark(ip);
            foreach (IPAddress ip in DnsMsg.Addresses(response, 28)) Mark(ip);
        }

        void Reply(byte[] q, Pkt p, DivertAddress a, byte[] dns)
        {
            byte[] query = Slice(q, p);
            Inject(BuildReply(q, p, DnsMsg.AnswerTo(query, dns, DnsMsg.UdpLimit(query, AnswerLimit)), Bin.U16(query, 0)), a);
        }

        void Inject(byte[] packet, DivertAddress a)
        {
            a.Outbound = false;
            a.Impostor = false;
            Divert.WinDivertHelperCalcChecksums(packet, (uint)packet.Length, ref a, 0);
            Send(packet, packet.Length, ref a);
        }

        static int Envelope(byte[] r, byte[] q, Pkt p, int proto)
        {
            if (p.V6)
            {
                r[0] = 0x60;
                Bin.W16(r, 4, r.Length - 40);
                r[6] = (byte)proto;
                r[7] = 64;
                Buffer.BlockCopy(q, 24, r, 8, 16);
                Buffer.BlockCopy(q, 8, r, 24, 16);
                return 40;
            }
            r[0] = 0x45;
            Bin.W16(r, 2, r.Length);
            Bin.W16(r, 6, 0x4000);
            r[8] = 64;
            r[9] = (byte)proto;
            Buffer.BlockCopy(q, 16, r, 12, 4);
            Buffer.BlockCopy(q, 12, r, 16, 4);
            return 20;
        }

        internal static byte[] BuildReply(byte[] q, Pkt p, byte[] dns, int id)
        {
            byte[] r = new byte[(p.V6 ? 48 : 28) + dns.Length];
            int ip = Envelope(r, q, p, 17);
            Bin.W16(r, ip, Bin.U16(q, p.L4 + 2));
            Bin.W16(r, ip + 2, Bin.U16(q, p.L4));
            Bin.W16(r, ip + 4, 8 + dns.Length);
            Buffer.BlockCopy(dns, 0, r, ip + 8, dns.Length);
            Bin.W16(r, ip + 8, id);
            return r;
        }

        internal static byte[] BuildUnreachable(byte[] q, Pkt p)
        {
            int quote = Math.Min(p.Total, p.Data + 8);
            byte[] r = new byte[(p.V6 ? 48 : 28) + quote];
            int ip = Envelope(r, q, p, p.V6 ? 58 : 1);
            r[ip] = (byte)(p.V6 ? 1 : 3);
            r[ip + 1] = (byte)(p.V6 ? 4 : 3);
            Buffer.BlockCopy(q, 0, r, ip + 8, quote);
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
