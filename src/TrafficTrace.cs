using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace EclipseConnection
{
    internal struct Flow : IEquatable<Flow>
    {
        public int Pid;
        public bool Udp;
        public bool V6;
        public ulong RemoteHigh;
        public ulong RemoteLow;
        public ulong LocalHigh;
        public ulong LocalLow;
        public int RemotePort;
        public int LocalPort;

        static void Load(byte[] b, int at, bool v6, out ulong high, out ulong low)
        {
            high = v6 ? BitConverter.ToUInt64(b, at) : BitConverter.ToUInt32(b, at);
            low = v6 ? BitConverter.ToUInt64(b, at + 8) : 0;
        }

        static IPAddress Make(bool v6, ulong high, ulong low)
        {
            if (!v6) return new IPAddress((long)high);
            byte[] a = new byte[16];
            Buffer.BlockCopy(BitConverter.GetBytes(high), 0, a, 0, 8);
            Buffer.BlockCopy(BitConverter.GetBytes(low), 0, a, 8, 8);
            return new IPAddress(a);
        }

        public void SetRemote(byte[] b, int at, int port)
        {
            Load(b, at, V6, out RemoteHigh, out RemoteLow);
            RemotePort = port;
        }

        public void SetLocal(byte[] b, int at, int port)
        {
            Load(b, at, V6, out LocalHigh, out LocalLow);
            LocalPort = port;
        }

        public IPAddress Remote
        {
            get { return Make(V6, RemoteHigh, RemoteLow); }
        }

        public IPAddress Local
        {
            get { return Make(V6, LocalHigh, LocalLow); }
        }

        public bool HasRemote
        {
            get { return RemotePort != 0 || RemoteHigh != 0 || RemoteLow != 0; }
        }

        public Flow Turned()
        {
            Flow f = this;
            f.RemoteHigh = LocalHigh;
            f.RemoteLow = LocalLow;
            f.RemotePort = LocalPort;
            f.LocalHigh = RemoteHigh;
            f.LocalLow = RemoteLow;
            f.LocalPort = RemotePort;
            return f;
        }

        public bool Equals(Flow o)
        {
            return Pid == o.Pid && Udp == o.Udp && V6 == o.V6 && LocalPort == o.LocalPort && RemotePort == o.RemotePort
                && RemoteHigh == o.RemoteHigh && RemoteLow == o.RemoteLow && LocalHigh == o.LocalHigh && LocalLow == o.LocalLow;
        }

        public override bool Equals(object obj)
        {
            return obj is Flow && Equals((Flow)obj);
        }

        public override int GetHashCode()
        {
            int h = Pid * 397 ^ LocalPort * 65599 ^ RemotePort * 31 ^ RemoteHigh.GetHashCode() ^ RemoteLow.GetHashCode();
            return Udp ? ~h : h;
        }
    }

    internal struct Transfer
    {
        public long Down;
        public long Up;
    }

    internal static class TraceRecord
    {
        public const int Send4 = 10;
        public const int Receive4 = 11;
        public const int Send6 = 26;
        public const int Receive6 = 27;
        public const int UdpSend4 = 42;
        public const int UdpReceive4 = 43;
        public const int UdpSend6 = 58;
        public const int UdpReceive6 = 59;

        static int Port(byte[] b, int at)
        {
            return (b[at] << 8) | b[at + 1];
        }

        public static bool Read(int id, byte[] data, int length, out Flow flow, out int size, out bool up)
        {
            flow = new Flow();
            size = 0;
            up = id == Send4 || id == Send6 || id == UdpSend4 || id == UdpSend6;
            bool v6 = id == Send6 || id == Receive6 || id == UdpSend6 || id == UdpReceive6;
            bool known = up || id == Receive4 || id == Receive6 || id == UdpReceive4 || id == UdpReceive6;
            int width = v6 ? 16 : 4;
            if (!known || data == null || length > data.Length || length < 12 + width * 2) return false;
            size = BitConverter.ToInt32(data, 4);
            if (size < 0) return false;
            flow.Pid = BitConverter.ToInt32(data, 0);
            flow.Udp = id == UdpSend4 || id == UdpReceive4 || id == UdpSend6 || id == UdpReceive6;
            flow.V6 = v6;
            flow.SetRemote(data, 8, Port(data, 8 + width * 2));
            flow.SetLocal(data, 8 + width, Port(data, 10 + width * 2));
            return true;
        }
    }

    internal sealed class TrafficTrace : IDisposable
    {
        const string SessionName = "EclipseConnection.Traffic";
        static readonly Guid KernelNetwork = new Guid("7DD42A49-5329-4832-8DFD-43D979153A88");
        const int MaxFlows = 8192;
        const int PropertiesSize = 120;
        const int NameRoom = 512;
        const int LogFileSize = 448;
        const uint RealTime = 0x100;
        const uint EventRecords = 0x10000000;
        const uint Stop = 1;
        const uint Flush = 3;
        const int Exists = 183;

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        delegate void RecordCallback(IntPtr record);

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern int StartTraceW(out ulong session, string name, IntPtr properties);

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern int ControlTraceW(ulong session, string name, IntPtr properties, uint control);

        [DllImport("advapi32.dll", ExactSpelling = true)]
        static extern int EnableTraceEx2(ulong session, ref Guid provider, uint code, byte level, ulong any, ulong all, uint timeout, IntPtr parameters);

        [DllImport("advapi32.dll", ExactSpelling = true, SetLastError = true)]
        static extern ulong OpenTraceW(IntPtr file);

        [DllImport("advapi32.dll", ExactSpelling = true)]
        static extern int ProcessTrace(ulong[] handles, uint count, IntPtr start, IntPtr end);

        [DllImport("advapi32.dll", ExactSpelling = true)]
        static extern int CloseTrace(ulong handle);

        readonly object gate = new object();
        readonly Dictionary<Flow, Transfer> flows = new Dictionary<Flow, Transfer>();
        readonly RecordCallback callback;
        readonly byte[] scratch = new byte[128];
        readonly long providerHigh;
        readonly long providerLow;
        ulong session;
        ulong reader;
        Thread pump;
        bool running;

        public int Error;

        public int Missed;

        public TrafficTrace() : this(KernelNetwork)
        {
        }

        internal TrafficTrace(Guid provider)
        {
            byte[] id = provider.ToByteArray();
            providerHigh = BitConverter.ToInt64(id, 0);
            providerLow = BitConverter.ToInt64(id, 8);
            callback = OnRecord;
        }

        public bool Running
        {
            get { lock (gate) return running; }
        }

        static IntPtr Properties(uint mode)
        {
            int total = PropertiesSize + NameRoom * 2;
            IntPtr p = Marshal.AllocHGlobal(total);
            Marshal.Copy(new byte[total], 0, p, total);
            Marshal.WriteInt32(p, 0, total);
            Marshal.WriteInt32(p, 40, 1);
            Marshal.WriteInt32(p, 44, 0x20000);
            Marshal.WriteInt32(p, 48, 64);
            Marshal.WriteInt32(p, 52, 4);
            Marshal.WriteInt32(p, 56, 64);
            Marshal.WriteInt32(p, 64, (int)mode);
            Marshal.WriteInt32(p, 68, 1);
            Marshal.WriteInt32(p, 112, 0);
            Marshal.WriteInt32(p, 116, PropertiesSize);
            return p;
        }

        static int Control(ulong handle, string name, uint control)
        {
            int missed;
            return Control(handle, name, control, out missed);
        }

        static int Control(ulong handle, string name, uint control, out int missed)
        {
            IntPtr p = Properties(0);
            try
            {
                int code = ControlTraceW(handle, name, p, control);
                missed = code == 0 ? Marshal.ReadInt32(p, 88) + Marshal.ReadInt32(p, 100) : 0;
                return code;
            }
            finally
            {
                Marshal.FreeHGlobal(p);
            }
        }

        public bool Start()
        {
            if (IntPtr.Size != 8)
            {
                Error = 50;
                return false;
            }
            lock (gate)
            {
                if (running) return true;
                flows.Clear();
            }
            IntPtr p = Properties(RealTime);
            try
            {
                Error = StartTraceW(out session, SessionName, p);
            }
            finally
            {
                Marshal.FreeHGlobal(p);
            }
            if (Error == Exists)
            {
                Control(0, SessionName, Stop);
                p = Properties(RealTime);
                try
                {
                    Error = StartTraceW(out session, SessionName, p);
                }
                finally
                {
                    Marshal.FreeHGlobal(p);
                }
            }
            if (Error != 0) return false;
            Guid provider = KernelNetwork;
            Error = EnableTraceEx2(session, ref provider, 1, 4, 0x30, 0, 0, IntPtr.Zero);
            if (Error != 0 || !Open(SessionName, RealTime | EventRecords, false))
            {
                Control(session, null, Stop);
                session = 0;
                return false;
            }
            lock (gate) running = true;
            pump = new Thread(Pump);
            pump.IsBackground = true;
            pump.Name = "Traffic";
            pump.Start();
            return true;
        }

        bool Open(string source, uint mode, bool file)
        {
            IntPtr name = Marshal.StringToHGlobalUni(source);
            IntPtr log = Marshal.AllocHGlobal(LogFileSize);
            try
            {
                Marshal.Copy(new byte[LogFileSize], 0, log, LogFileSize);
                Marshal.WriteIntPtr(log, file ? 0 : 8, name);
                Marshal.WriteInt32(log, 28, (int)mode);
                Marshal.WriteIntPtr(log, 424, Marshal.GetFunctionPointerForDelegate(callback));
                reader = OpenTraceW(log);
                if (reader != ulong.MaxValue) return true;
                Error = Marshal.GetLastWin32Error();
                return false;
            }
            finally
            {
                Marshal.FreeHGlobal(log);
                Marshal.FreeHGlobal(name);
            }
        }

        internal int Replay(string path)
        {
            if (!Open(path, EventRecords, true)) return Error;
            int code = ProcessTrace(new ulong[] { reader }, 1, IntPtr.Zero, IntPtr.Zero);
            CloseTrace(reader);
            return code;
        }

        void Pump()
        {
            int code = ProcessTrace(new ulong[] { reader }, 1, IntPtr.Zero, IntPtr.Zero);
            lock (gate)
            {
                if (running) Error = code;
                running = false;
            }
        }

        void OnRecord(IntPtr at)
        {
            try
            {
                if (Marshal.ReadInt64(at, 24) != providerHigh || Marshal.ReadInt64(at, 32) != providerLow) return;
                int length = (ushort)Marshal.ReadInt16(at, 86);
                IntPtr data = Marshal.ReadIntPtr(at, 96);
                if (length == 0 || length > scratch.Length || data == IntPtr.Zero) return;
                Marshal.Copy(data, scratch, 0, length);
                Count((ushort)Marshal.ReadInt16(at, 40), scratch, length);
            }
            catch (Exception)
            {
            }
        }

        internal void Count(int id, byte[] data, int length)
        {
            Flow flow;
            int size;
            bool up;
            if (!TraceRecord.Read(id, data, length, out flow, out size, out up)) return;
            lock (gate)
            {
                Transfer t;
                if (!flows.TryGetValue(flow, out t) && flows.Count >= MaxFlows) return;
                if (up) t.Up += size;
                else t.Down += size;
                flows[flow] = t;
            }
        }

        public Dictionary<Flow, Transfer> Take()
        {
            int missed;
            if (session != 0 && Control(session, null, Flush, out missed) == 0) Missed = missed;
            lock (gate)
            {
                Dictionary<Flow, Transfer> copy = new Dictionary<Flow, Transfer>(flows);
                flows.Clear();
                return copy;
            }
        }

        public void Dispose()
        {
            lock (gate) running = false;
            if (session != 0)
            {
                Control(session, null, Stop);
                session = 0;
            }
            if (reader != 0 && reader != ulong.MaxValue) CloseTrace(reader);
            reader = 0;
            if (pump != null) pump.Join(2000);
            pump = null;
            lock (gate) flows.Clear();
            GC.KeepAlive(callback);
        }

        public static void Sweep()
        {
            if (IntPtr.Size == 8) Control(0, SessionName, Stop);
        }

        public static string Reason(int code)
        {
            return code == 5 ? Lang.T("traf.denied") : new System.ComponentModel.Win32Exception(code).Message;
        }
    }
}
