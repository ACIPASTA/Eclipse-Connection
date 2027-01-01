using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace EclipseConnection
{
    internal enum LinkState
    {
        Open,
        Opening,
        Closing,
        Waiting,
        Datagram
    }

    internal sealed class AppLink
    {
        public Flow Flow;
        public LinkState State;
        public long Down;
        public long Up;
        public double DownRate;
        public double UpRate;
        public long LastActive;

        public bool Live
        {
            get { return State != LinkState.Waiting; }
        }
    }

    internal sealed class AppTraffic
    {
        public string Key = "";
        public string Name = "";
        public string File = "";
        public string Path = "";
        public readonly List<int> Pids = new List<int>();
        public readonly List<AppLink> Links = new List<AppLink>();
        public long Down;
        public long Up;
        public double DownRate;
        public double UpRate;
        public int Live;
        public int Waiting;
        public bool Window;
        public bool Windows;
        public bool Odd;

        public double Rate
        {
            get { return DownRate + UpRate; }
        }

        public bool Background
        {
            get { return !Window && !Windows && Live > 0; }
        }
    }

    internal sealed class TrafficSnapshot
    {
        public List<AppTraffic> Apps = new List<AppTraffic>();
        public bool Measured;
        public int Error;
        public bool Missed;
        public bool Rated;
        public double DownRate = -1;
        public double UpRate = -1;
        public long Down;
        public long Up;
        public int Live;
        public int Active;
        public double Seconds;
    }

    internal static class LinkTable
    {
        static readonly int[] Rows = { 24, 56, 12, 28 };

        static int Port(byte[] t, int at)
        {
            return (t[at] << 8) | t[at + 1];
        }

        static byte[] Fetch(bool udp, bool v6)
        {
            byte[] buffer = new byte[16384];
            for (int attempt = 0; attempt < 5; attempt++)
            {
                int size = buffer.Length;
                uint code = udp
                    ? Win32.GetExtendedUdpTable(buffer, ref size, false, v6 ? 23 : 2, 1, 0)
                    : Win32.GetExtendedTcpTable(buffer, ref size, false, v6 ? 23 : 2, 5, 0);
                if (code == 0) return buffer;
                if (code != 122) return null;
                buffer = new byte[size + 8192];
            }
            return null;
        }

        static LinkState StateOf(int code)
        {
            if (code == 2) return LinkState.Waiting;
            if (code == 5) return LinkState.Open;
            return code == 3 || code == 4 ? LinkState.Opening : LinkState.Closing;
        }

        internal static void Parse(byte[] t, bool udp, bool v6, List<AppLink> list)
        {
            if (t == null || t.Length < 4) return;
            int row = Rows[(udp ? 2 : 0) + (v6 ? 1 : 0)];
            int count = BitConverter.ToInt32(t, 0);
            for (int i = 0; i < count; i++)
            {
                int at = 4 + i * row;
                if (at + row > t.Length) break;
                AppLink link = new AppLink();
                link.Flow.Udp = udp;
                link.Flow.V6 = v6;
                if (udp)
                {
                    link.Flow.SetLocal(t, at, Port(t, at + (v6 ? 20 : 4)));
                    link.Flow.Pid = BitConverter.ToInt32(t, at + row - 4);
                    link.State = LinkState.Waiting;
                }
                else
                {
                    link.Flow.SetLocal(t, at + (v6 ? 0 : 4), Port(t, at + (v6 ? 20 : 8)));
                    link.State = StateOf(BitConverter.ToInt32(t, at + (v6 ? 48 : 0)));
                    if (link.State != LinkState.Waiting) link.Flow.SetRemote(t, at + (v6 ? 24 : 12), Port(t, at + (v6 ? 44 : 16)));
                    link.Flow.Pid = BitConverter.ToInt32(t, at + row - 4);
                }
                if (link.Flow.Pid != 0) list.Add(link);
            }
        }

        public static List<AppLink> Read()
        {
            List<AppLink> list = new List<AppLink>();
            Parse(Fetch(false, false), false, false, list);
            Parse(Fetch(false, true), false, true, list);
            Parse(Fetch(true, false), true, false, list);
            Parse(Fetch(true, true), true, true, list);
            return list;
        }
    }

    internal sealed class AppNames
    {
        const int Limit = 512;
        const int MaxName = 60;

        sealed class Label
        {
            public string Name;
            public string File;
        }

        readonly ProcessNames paths = new ProcessNames();
        readonly Dictionary<string, Label> labels = new Dictionary<string, Label>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<int, string> unnamed = new Dictionary<int, string>();

        public string Path(int pid)
        {
            return paths.Path(pid);
        }

        public void Forget()
        {
            unnamed.Clear();
        }

        public string NameFor(int pid)
        {
            if (pid == 4) return "System";
            string name;
            if (unnamed.TryGetValue(pid, out name)) return name;
            try
            {
                using (Process p = Process.GetProcessById(pid)) name = p.ProcessName + ".exe";
            }
            catch (Exception)
            {
                name = "";
            }
            unnamed[pid] = name;
            return name;
        }

        static string Tidy(string text)
        {
            string s = (text ?? "").Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ').Trim();
            return s.Length > MaxName ? s.Substring(0, MaxName) : s;
        }

        public void Fill(AppTraffic app)
        {
            Label label;
            if (!labels.TryGetValue(app.Path, out label))
            {
                label = new Label();
                label.File = System.IO.Path.GetFileName(app.Path);
                try
                {
                    label.Name = Tidy(FileVersionInfo.GetVersionInfo(app.Path).FileDescription);
                }
                catch (Exception)
                {
                    label.Name = "";
                }
                if (label.Name.Length == 0) label.Name = label.File;
                if (labels.Count >= Limit) labels.Clear();
                labels[app.Path] = label;
            }
            app.Name = label.Name;
            app.File = label.File;
        }
    }

    internal static class OpenWindows
    {
        const int Cloaked = 14;
        const int Limit = 4096;

        public static HashSet<int> Owners()
        {
            HashSet<int> pids = new HashSet<int>();
            int seen = 0;
            Win32.WindowVisitor inner = delegate(IntPtr h, IntPtr state)
            {
                int pid;
                Win32.GetWindowThreadProcessId(h, out pid);
                pids.Add(pid);
                return ++seen < Limit;
            };
            Win32.WindowVisitor outer = delegate(IntPtr h, IntPtr state)
            {
                if (!Win32.IsWindowVisible(h) || Win32.GetWindowTextLength(h) == 0) return true;
                int hidden;
                if (Win32.DwmGetWindowAttribute(h, Cloaked, out hidden, 4) == 0 && hidden != 0) return true;
                int pid;
                Win32.GetWindowThreadProcessId(h, out pid);
                pids.Add(pid);
                Win32.EnumChildWindows(h, inner, IntPtr.Zero);
                return ++seen < Limit;
            };
            try
            {
                Win32.EnumWindows(outer, IntPtr.Zero);
            }
            catch (Exception)
            {
            }
            GC.KeepAlive(inner);
            GC.KeepAlive(outer);
            return pids;
        }
    }

    internal sealed class TrafficWatch : IDisposable
    {
        const int DatagramSeconds = 15;
        const int AddressSeconds = 30;
        const int ActiveRate = 1;

        sealed class Totals
        {
            public long Down;
            public long Up;
        }

        readonly object gate = new object();
        readonly AppNames names = new AppNames();
        readonly Dictionary<Flow, AppLink> known = new Dictionary<Flow, AppLink>();
        readonly Dictionary<string, Totals> totals = new Dictionary<string, Totals>(StringComparer.OrdinalIgnoreCase);
        readonly string windowsFolder = Environment.GetFolderPath(Environment.SpecialFolder.Windows).TrimEnd('\\') + "\\";
        readonly string tempFolder = System.IO.Path.GetTempPath().TrimEnd('\\') + "\\";
        HashSet<IPAddress> own = new HashSet<IPAddress>();
        TrafficTrace trace;
        bool tried;
        bool disposed;
        int error;
        long started;
        long last;
        long ownStamp;
        string adapter = "";
        long adapterDown;
        long adapterUp;
        long baseDown;
        long baseUp;

        static long Now()
        {
            return Stopwatch.GetTimestamp();
        }

        static double Between(long from, long to)
        {
            return (to - from) / (double)Stopwatch.Frequency;
        }

        static HashSet<IPAddress> Addresses()
        {
            HashSet<IPAddress> set = new HashSet<IPAddress>();
            try
            {
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    foreach (UnicastIPAddressInformation u in ni.GetIPProperties().UnicastAddresses)
                    {
                        set.Add(u.Address.AddressFamily == AddressFamily.InterNetworkV6 ? new IPAddress(u.Address.GetAddressBytes()) : u.Address);
                    }
                }
            }
            catch (Exception)
            {
            }
            return set;
        }

        static bool Group(IPAddress a)
        {
            if (a.AddressFamily == AddressFamily.InterNetworkV6) return a.IsIPv6Multicast;
            byte first = a.GetAddressBytes()[0];
            return first >= 224;
        }

        static bool Local(IPAddress a, ICollection<IPAddress> own)
        {
            return own.Contains(a) || IPAddress.IsLoopback(a) || Group(a) || a.Equals(IPAddress.Any) || a.Equals(IPAddress.IPv6Any);
        }

        internal static Flow Orient(Flow f, ICollection<IPAddress> own)
        {
            return Local(f.Remote, own) && !Local(f.Local, own) ? f.Turned() : f;
        }

        static bool Inside(Flow f)
        {
            return f.HasRemote ? IPAddress.IsLoopback(f.Remote) : IPAddress.IsLoopback(f.Local);
        }

        static NetworkInterface Adapter()
        {
            uint index;
            if (Win32.GetBestInterface(BitConverter.ToUInt32(new byte[] { 1, 1, 1, 1 }, 0), out index) != 0) return null;
            foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up || !ni.Supports(NetworkInterfaceComponent.IPv4)) continue;
                IPv4InterfaceProperties p = ni.GetIPProperties().GetIPv4Properties();
                if (p != null && p.Index == (int)index) return ni;
            }
            return null;
        }

        void Total(TrafficSnapshot s, double seconds)
        {
            try
            {
                NetworkInterface ni = Adapter();
                if (ni == null)
                {
                    adapter = "";
                    return;
                }
                IPInterfaceStatistics st = ni.GetIPStatistics();
                if (ni.Id == adapter && st.BytesReceived >= adapterDown && st.BytesSent >= adapterUp)
                {
                    if (seconds > 0)
                    {
                        s.DownRate = (st.BytesReceived - adapterDown) / seconds;
                        s.UpRate = (st.BytesSent - adapterUp) / seconds;
                    }
                }
                else
                {
                    adapter = ni.Id;
                    baseDown = st.BytesReceived;
                    baseUp = st.BytesSent;
                }
                adapterDown = st.BytesReceived;
                adapterUp = st.BytesSent;
                s.Down = adapterDown - baseDown;
                s.Up = adapterUp - baseUp;
            }
            catch (Exception)
            {
                adapter = "";
            }
        }

        void Begin(long now)
        {
            if (!tried)
            {
                tried = true;
                trace = new TrafficTrace();
                if (!trace.Start())
                {
                    error = trace.Error;
                    Log.Write(Lang.F("log.traffic", TrafficTrace.Reason(error)));
                    trace.Dispose();
                    trace = null;
                }
            }
            if (started == 0) started = now;
            if (ownStamp == 0 || Between(ownStamp, now) > AddressSeconds)
            {
                own = Addresses();
                ownStamp = now;
                names.Forget();
            }
        }

        string KeyOf(int pid, out string path)
        {
            path = names.Path(pid);
            return path.Length > 0 ? path : "pid:" + names.NameFor(pid);
        }

        public TrafficSnapshot Sample()
        {
            lock (gate)
            {
                if (disposed) return null;
                long now = Now();
                Begin(now);
                double seconds = last == 0 ? 0 : Between(last, now);
                last = now;
                TrafficSnapshot s = new TrafficSnapshot();
                s.Seconds = Between(started, now);
                s.Rated = seconds > 0;
                Total(s, seconds);
                Dictionary<Flow, Transfer> moved = new Dictionary<Flow, Transfer>();
                if (trace != null)
                {
                    foreach (KeyValuePair<Flow, Transfer> f in trace.Take())
                    {
                        Flow key = Orient(f.Key, own);
                        Transfer sum;
                        moved.TryGetValue(key, out sum);
                        sum.Down += f.Value.Down;
                        sum.Up += f.Value.Up;
                        moved[key] = sum;
                    }
                    if (!trace.Running) error = trace.Error;
                    s.Missed = trace.Missed > 0;
                }
                s.Measured = trace != null && trace.Running;
                s.Error = error;
                Build(s, LinkTable.Read(), moved, seconds, now);
                return s;
            }
        }

        internal void Build(TrafficSnapshot s, List<AppLink> table, Dictionary<Flow, Transfer> moved, double seconds, long now)
        {
            Dictionary<Flow, AppLink> present = new Dictionary<Flow, AppLink>();
            Dictionary<string, AppTraffic> apps = new Dictionary<string, AppTraffic>(StringComparer.OrdinalIgnoreCase);
            foreach (AppLink row in table)
            {
                if (Inside(row.Flow) || present.ContainsKey(row.Flow)) continue;
                AppLink before;
                if (known.TryGetValue(row.Flow, out before))
                {
                    row.Down = before.Down;
                    row.Up = before.Up;
                    row.LastActive = before.LastActive;
                }
                present[row.Flow] = row;
            }
            foreach (KeyValuePair<Flow, AppLink> k in known)
            {
                if (k.Value.State != LinkState.Datagram || present.ContainsKey(k.Key) || Between(k.Value.LastActive, now) > DatagramSeconds) continue;
                AppLink link = new AppLink();
                link.Flow = k.Key;
                link.State = LinkState.Datagram;
                link.Down = k.Value.Down;
                link.Up = k.Value.Up;
                link.LastActive = k.Value.LastActive;
                present[k.Key] = link;
            }
            foreach (KeyValuePair<Flow, Transfer> m in moved)
            {
                if (Inside(m.Key)) continue;
                string path;
                string key = KeyOf(m.Key.Pid, out path);
                Totals total;
                if (!totals.TryGetValue(key, out total)) totals[key] = total = new Totals();
                total.Down += m.Value.Down;
                total.Up += m.Value.Up;
                AppTraffic app = AppFor(apps, m.Key.Pid);
                if (seconds > 0)
                {
                    app.DownRate += m.Value.Down / seconds;
                    app.UpRate += m.Value.Up / seconds;
                }
                AppLink link;
                if (!present.TryGetValue(m.Key, out link))
                {
                    if (!m.Key.Udp) continue;
                    link = new AppLink();
                    link.Flow = m.Key;
                    link.State = LinkState.Datagram;
                    present[m.Key] = link;
                }
                link.Down += m.Value.Down;
                link.Up += m.Value.Up;
                link.LastActive = now;
                if (seconds <= 0) continue;
                link.DownRate = m.Value.Down / seconds;
                link.UpRate = m.Value.Up / seconds;
            }
            known.Clear();
            foreach (KeyValuePair<Flow, AppLink> p in present)
            {
                known[p.Key] = p.Value;
                AppTraffic app = AppFor(apps, p.Key.Pid);
                app.Links.Add(p.Value);
                if (p.Value.Live) app.Live++;
                else app.Waiting++;
            }
            HashSet<string> shown = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (int pid in OpenWindows.Owners())
            {
                string path = names.Path(pid);
                if (path.Length > 0) shown.Add(path);
            }
            foreach (AppTraffic app in apps.Values)
            {
                Totals total;
                if (totals.TryGetValue(app.Key, out total))
                {
                    app.Down = total.Down;
                    app.Up = total.Up;
                }
                app.Window = shown.Contains(app.Path);
                s.Live += app.Live;
                if (app.Live > 0) s.Active++;
                app.Links.Sort(ByActivity);
                s.Apps.Add(app);
            }
            s.Apps.Sort(ByTraffic);
        }

        static int ByActivity(AppLink x, AppLink y)
        {
            int c = (y.DownRate + y.UpRate).CompareTo(x.DownRate + x.UpRate);
            if (c == 0) c = (y.Down + y.Up).CompareTo(x.Down + x.Up);
            if (c == 0) c = x.State.CompareTo(y.State);
            return c != 0 ? c : x.Flow.LocalPort.CompareTo(y.Flow.LocalPort);
        }

        static int ByTraffic(AppTraffic x, AppTraffic y)
        {
            bool busy = x.Rate >= ActiveRate;
            if (busy != y.Rate >= ActiveRate) return busy ? -1 : 1;
            int c = busy ? y.Rate.CompareTo(x.Rate) : 0;
            if (c == 0) c = (y.Down + y.Up).CompareTo(x.Down + x.Up);
            if (c == 0) c = y.Live.CompareTo(x.Live);
            return c != 0 ? c : string.Compare(x.Name, y.Name, StringComparison.CurrentCultureIgnoreCase);
        }

        AppTraffic AppFor(Dictionary<string, AppTraffic> apps, int pid)
        {
            string path;
            string key = KeyOf(pid, out path);
            AppTraffic app;
            if (!apps.TryGetValue(key, out app))
            {
                app = new AppTraffic();
                app.Key = key;
                app.Path = path;
                if (path.Length > 0)
                {
                    names.Fill(app);
                    app.Windows = path.StartsWith(windowsFolder, StringComparison.OrdinalIgnoreCase);
                    app.Odd = path.StartsWith(tempFolder, StringComparison.OrdinalIgnoreCase)
                        || path.IndexOf("\\AppData\\Local\\Temp\\", StringComparison.OrdinalIgnoreCase) >= 0
                        || path.StartsWith(windowsFolder + "Temp\\", StringComparison.OrdinalIgnoreCase);
                    if (app.Odd) app.Windows = false;
                }
                else
                {
                    string name = names.NameFor(pid);
                    app.Name = name.Length > 0 ? name : Lang.T("traf.unknown");
                    app.File = name;
                    app.Windows = pid == 4;
                }
                apps[key] = app;
            }
            if (!app.Pids.Contains(pid)) app.Pids.Add(pid);
            return app;
        }

        public void Stop()
        {
            lock (gate)
            {
                if (trace != null) trace.Dispose();
                trace = null;
                tried = false;
                error = 0;
                started = 0;
                last = 0;
                adapter = "";
                known.Clear();
                totals.Clear();
            }
        }

        public void Dispose()
        {
            lock (gate) disposed = true;
            Stop();
        }
    }
}
