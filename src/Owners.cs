using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace EclipseConnection
{
    internal sealed class Owners
    {
        readonly object gate = new object();
        byte[] tcp4 = new byte[32768];
        byte[] tcp6 = new byte[32768];
        byte[] udp4 = new byte[16384];
        byte[] udp6 = new byte[16384];

        static byte[] Fetch(bool tcp, bool v6, ref byte[] buf)
        {
            for (int attempt = 0; attempt < 5; attempt++)
            {
                int size = buf.Length;
                uint rc = tcp
                    ? Win32.GetExtendedTcpTable(buf, ref size, false, v6 ? 23 : 2, 5, 0)
                    : Win32.GetExtendedUdpTable(buf, ref size, false, v6 ? 23 : 2, 1, 0);
                if (rc == 0) return buf;
                if (rc != 122) return null;
                buf = new byte[size + 8192];
            }
            return null;
        }

        static int Port(byte[] t, int o)
        {
            return (t[o] << 8) | t[o + 1];
        }

        public int Tcp(byte[] b, Pkt p)
        {
            int localPort = p.SrcPort(b);
            int remotePort = p.DstPort(b);
            lock (gate)
            {
                if (!p.V6)
                {
                    byte[] t = Fetch(true, false, ref tcp4);
                    if (t == null) return -1;
                    int n = BitConverter.ToInt32(t, 0);
                    for (int i = 0; i < n; i++)
                    {
                        int r = 4 + i * 24;
                        if (r + 24 > t.Length) break;
                        if (Port(t, r + 8) != localPort || Port(t, r + 16) != remotePort) continue;
                        if (!Bin.Same(t, r + 12, b, p.DstAddr, 4)) continue;
                        return BitConverter.ToInt32(t, r + 20);
                    }
                }
                else
                {
                    byte[] t = Fetch(true, true, ref tcp6);
                    if (t == null) return -1;
                    int n = BitConverter.ToInt32(t, 0);
                    for (int i = 0; i < n; i++)
                    {
                        int r = 4 + i * 56;
                        if (r + 56 > t.Length) break;
                        if (Port(t, r + 20) != localPort || Port(t, r + 44) != remotePort) continue;
                        if (!Bin.Same(t, r + 24, b, p.DstAddr, 16)) continue;
                        return BitConverter.ToInt32(t, r + 52);
                    }
                }
            }
            return -1;
        }

        public int Udp(byte[] b, Pkt p)
        {
            int localPort = p.SrcPort(b);
            int wildcard = -1;
            lock (gate)
            {
                if (!p.V6)
                {
                    byte[] t = Fetch(false, false, ref udp4);
                    if (t == null) return -1;
                    int n = BitConverter.ToInt32(t, 0);
                    for (int i = 0; i < n; i++)
                    {
                        int r = 4 + i * 12;
                        if (r + 12 > t.Length) break;
                        if (Port(t, r + 4) != localPort) continue;
                        if (Bin.Same(t, r, b, p.SrcAddr, 4)) return BitConverter.ToInt32(t, r + 8);
                        if (Bin.Zero(t, r, 4)) wildcard = BitConverter.ToInt32(t, r + 8);
                    }
                }
                else
                {
                    byte[] t = Fetch(false, true, ref udp6);
                    if (t == null) return -1;
                    int n = BitConverter.ToInt32(t, 0);
                    for (int i = 0; i < n; i++)
                    {
                        int r = 4 + i * 28;
                        if (r + 28 > t.Length) break;
                        if (Port(t, r + 20) != localPort) continue;
                        if (Bin.Same(t, r, b, p.SrcAddr, 16)) return BitConverter.ToInt32(t, r + 24);
                        if (Bin.Zero(t, r, 16)) wildcard = BitConverter.ToInt32(t, r + 24);
                    }
                }
            }
            return wildcard;
        }
    }

    internal sealed class ProcessNames
    {
        sealed class Entry
        {
            public string Path;
            public long Stamp;
        }

        readonly Dictionary<int, Entry> map = new Dictionary<int, Entry>();
        readonly object gate = new object();

        public string Path(int pid)
        {
            if (pid <= 4) return "";
            long now = Stopwatch.GetTimestamp();
            long limit = Stopwatch.Frequency * 15;
            lock (gate)
            {
                Entry e;
                if (map.TryGetValue(pid, out e) && now - e.Stamp < limit) return e.Path;
            }
            string path = Query(pid);
            lock (gate)
            {
                if (map.Count > 1024) map.Clear();
                Entry e = new Entry();
                e.Path = path;
                e.Stamp = now;
                map[pid] = e;
            }
            return path;
        }

        static string Query(int pid)
        {
            IntPtr h = Win32.OpenProcess(Win32.ProcessQueryLimited, false, pid);
            if (h == IntPtr.Zero) return "";
            try
            {
                StringBuilder sb = new StringBuilder(1024);
                int size = sb.Capacity;
                if (Win32.QueryFullProcessImageName(h, 0, sb, ref size)) return sb.ToString();
                return "";
            }
            finally
            {
                Win32.CloseHandle(h);
            }
        }
    }

    internal sealed class Targets
    {
        readonly HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        readonly List<string> suffixes = new List<string>();
        readonly List<string> folders = new List<string>();
        readonly List<string> closedFolders = new List<string>();
        readonly HashSet<string> domains = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        readonly HashSet<string> closed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public Targets(IEnumerable<TargetApp> apps)
        {
            if (apps == null) return;
            foreach (TargetApp app in apps)
            {
                if (app == null || !app.Enabled) continue;
                foreach (string raw in app.Processes)
                {
                    string x = (raw ?? "").Trim().Replace('/', '\\');
                    if (x.Length == 0) continue;
                    if (x[x.Length - 1] == '\\')
                    {
                        string folder = "\\" + x.Trim('\\') + "\\";
                        if (folder.Length < 4) continue;
                        folders.Add(folder);
                        if (app.BuiltIn) closedFolders.Add(folder);
                        continue;
                    }
                    if (x.IndexOf('\\') >= 0) suffixes.Add("\\" + x.TrimStart('\\'));
                    else names.Add(x);
                    if (app.BuiltIn) closed.Add(x.Substring(x.LastIndexOf('\\') + 1));
                }
                foreach (string raw in app.Domains)
                {
                    string d = (raw ?? "").Trim().Trim('.').ToLowerInvariant();
                    if (d.StartsWith("*.", StringComparison.Ordinal)) d = d.Substring(2);
                    if (d.Length > 0) domains.Add(d);
                }
            }
        }

        public int ProcessCount
        {
            get { return names.Count + suffixes.Count + folders.Count; }
        }

        public int DomainCount
        {
            get { return domains.Count; }
        }

        static string FileOf(string path)
        {
            return path.Substring(path.LastIndexOf('\\') + 1);
        }

        static bool Inside(string path, List<string> list)
        {
            foreach (string f in list)
            {
                if (path.IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }
            return false;
        }

        public bool Closed(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            return Inside(path, closedFolders) || (closed.Contains(FileOf(path)) && Match(path));
        }

        public bool Match(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            if (names.Contains(FileOf(path))) return true;
            foreach (string s in suffixes)
            {
                if (path.EndsWith(s, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return Inside(path, folders);
        }

        public bool MatchDomain(string host)
        {
            if (string.IsNullOrEmpty(host) || domains.Count == 0) return false;
            string h = host.TrimEnd('.');
            while (true)
            {
                if (domains.Contains(h)) return true;
                int i = h.IndexOf('.');
                if (i < 0) return false;
                h = h.Substring(i + 1);
            }
        }
    }
}
