using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.NetworkInformation;
using System.Text;

namespace EclipseConnection
{
    internal struct DnsRecord
    {
        public int Section;
        public int Type;
        public int TtlAt;
        public int Data;
        public int Length;

        public int End
        {
            get { return Data + Length; }
        }
    }

    internal static class DnsMsg
    {
        const int TypeA = 1;
        const int TypeSoa = 6;
        const int TypeAaaa = 28;
        const int TypeOpt = 41;
        const int FailureSeconds = 3;

        public static bool ParseQuery(byte[] b, int off, int len, out string name, out int qtype, out int qclass)
        {
            name = null;
            qtype = 0;
            qclass = 0;
            if (len < 17) return false;
            int flags = Bin.U16(b, off + 2);
            if ((flags & 0x8000) != 0 || ((flags >> 11) & 15) != 0) return false;
            if (Bin.U16(b, off + 4) != 1) return false;
            int p = off + 12;
            int end = off + len;
            StringBuilder sb = new StringBuilder(64);
            while (true)
            {
                if (p >= end) return false;
                int l = b[p++];
                if (l == 0) break;
                if (l > 63 || p + l > end) return false;
                if (sb.Length > 0) sb.Append('.');
                for (int i = 0; i < l; i++)
                {
                    char c = (char)b[p + i];
                    if (c >= 'A' && c <= 'Z') c = (char)(c + 32);
                    sb.Append(c);
                }
                p += l;
                if (sb.Length > 253) return false;
            }
            if (p + 4 > end) return false;
            qtype = Bin.U16(b, p);
            qclass = Bin.U16(b, p + 2);
            name = sb.ToString();
            return name.Length > 0;
        }

        public static byte[] BuildQuery(string host, int qtype)
        {
            List<byte> q = new List<byte>();
            q.AddRange(new byte[] { 0, 0, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0 });
            foreach (string label in host.Split('.'))
            {
                if (label.Length == 0) continue;
                byte[] lb = Encoding.ASCII.GetBytes(label);
                q.Add((byte)lb.Length);
                q.AddRange(lb);
            }
            q.Add(0);
            q.Add((byte)(qtype >> 8));
            q.Add((byte)qtype);
            q.Add(0);
            q.Add(1);
            return q.ToArray();
        }

        public static bool SameQuestion(byte[] q, byte[] r)
        {
            if (q == null || r == null || q.Length < 17 || r.Length < 17 || Bin.U16(q, 4) != 1 || Bin.U16(r, 4) != 1) return false;
            int end = SkipName(q, 12);
            if (end < 0 || end + 4 > q.Length || end + 4 > r.Length) return false;
            for (int i = 12; i < end + 4; i++)
            {
                int a = q[i];
                int b = r[i];
                if (a >= 'A' && a <= 'Z') a += 32;
                if (b >= 'A' && b <= 'Z') b += 32;
                if (a != b) return false;
            }
            return true;
        }

        static int SkipName(byte[] r, int p)
        {
            while (p < r.Length)
            {
                int l = r[p];
                if (l == 0) return p + 1;
                if ((l & 0xC0) == 0xC0) return p + 2;
                p += 1 + l;
            }
            return -1;
        }

        static int QuestionEnd(byte[] r)
        {
            int p = 12;
            for (int i = Bin.U16(r, 4); i > 0; i--)
            {
                p = SkipName(r, p);
                if (p < 0 || p + 4 > r.Length) return -1;
                p += 4;
            }
            return p;
        }

        internal static List<DnsRecord> Records(byte[] r)
        {
            List<DnsRecord> list = new List<DnsRecord>();
            if (r == null || r.Length < 12) return list;
            int p = QuestionEnd(r);
            if (p < 0) return list;
            for (int section = 0; section < 3; section++)
            {
                for (int i = Bin.U16(r, 6 + section * 2); i > 0; i--)
                {
                    p = SkipName(r, p);
                    if (p < 0 || p + 10 > r.Length) return list;
                    DnsRecord x = new DnsRecord();
                    x.Section = section;
                    x.Type = Bin.U16(r, p);
                    x.TtlAt = p + 4;
                    x.Data = p + 10;
                    x.Length = Bin.U16(r, p + 8);
                    if (x.End > r.Length) return list;
                    list.Add(x);
                    p = x.End;
                }
            }
            return list;
        }

        public static bool Good(byte[] r)
        {
            if (r == null || r.Length < 12 || (r[2] & 0x80) == 0) return false;
            int code = r[3] & 15;
            return code == 0 || code == 3;
        }

        public static int MinTtl(byte[] r)
        {
            if (r == null || r.Length < 12) return 0;
            long min = long.MaxValue;
            foreach (DnsRecord x in Records(r))
            {
                if (x.Section == 0) min = Math.Min(min, Bin.U32(r, x.TtlAt));
            }
            return min == long.MaxValue ? 60 : (int)Math.Min(min, 86400);
        }

        public static int KeepSeconds(byte[] r)
        {
            if (!Good(r)) return FailureSeconds;
            long negative = 60;
            foreach (DnsRecord x in Records(r))
            {
                if (x.Section == 0) return Math.Max(30, Math.Min(MinTtl(r), 600));
                if (x.Section == 1 && x.Type == TypeSoa && x.Length >= 20) negative = Math.Min(Bin.U32(r, x.TtlAt), Bin.U32(r, x.End - 4));
            }
            return (int)Math.Max(10, Math.Min(negative, 300));
        }

        public static byte[] Aged(byte[] r, long seconds, int floor)
        {
            byte[] copy = (byte[])r.Clone();
            foreach (DnsRecord x in Records(copy))
            {
                if (x.Type == TypeOpt) continue;
                Bin.W32(copy, x.TtlAt, (uint)Math.Max(floor, Bin.U32(copy, x.TtlAt) - seconds));
            }
            return copy;
        }

        public static byte[] Fit(byte[] r, int limit)
        {
            if (r == null || r.Length <= limit) return r;
            int question = QuestionEnd(r);
            if (question < 16 || question > limit) question = 12;
            int qtype = question > 12 ? Bin.U16(r, question - 4) : 0;
            int total = Bin.U16(r, 6);
            int kept = 0;
            int cut = question;
            bool useful = false;
            foreach (DnsRecord x in Records(r))
            {
                if (x.Section != 0 || x.End > limit) break;
                kept++;
                cut = x.End;
                if (x.Type == qtype) useful = true;
            }
            bool enough = question > 12 && (kept == total || (useful && (qtype == TypeA || qtype == TypeAaaa)));
            if (!enough)
            {
                kept = 0;
                cut = question;
            }
            byte[] s = new byte[cut];
            Buffer.BlockCopy(r, 0, s, 0, cut);
            if (question == 12) Bin.W16(s, 4, 0);
            Bin.W16(s, 6, kept);
            Bin.W16(s, 8, 0);
            Bin.W16(s, 10, 0);
            if (!enough) s[2] |= 2;
            return s;
        }

        public static int UdpLimit(byte[] q, int ceiling)
        {
            foreach (DnsRecord x in Records(q))
            {
                if (x.Type == TypeOpt) return Math.Max(512, Math.Min(Bin.U16(q, x.TtlAt - 2), ceiling));
            }
            return 512;
        }

        public static byte[] AnswerTo(byte[] query, byte[] stored, int limit)
        {
            byte[] r = Fit(stored, limit);
            if (ReferenceEquals(r, stored)) r = (byte[])stored.Clone();
            if (SameQuestion(query, r)) Buffer.BlockCopy(query, 12, r, 12, SkipName(query, 12) - 12);
            r[0] = query[0];
            r[1] = query[1];
            return r;
        }

        public static List<IPAddress> Addresses(byte[] r, int qtype)
        {
            List<IPAddress> list = new List<IPAddress>();
            foreach (DnsRecord x in Records(r))
            {
                if (x.Section != 0 || x.Type != qtype) continue;
                if (!(x.Type == TypeA && x.Length == 4) && !(x.Type == TypeAaaa && x.Length == 16)) continue;
                byte[] a = new byte[x.Length];
                Buffer.BlockCopy(r, x.Data, a, 0, x.Length);
                list.Add(new IPAddress(a));
            }
            return list;
        }
    }

    internal static class LocalNames
    {
        static readonly string[] Reserved = { "local", "localhost", "localdomain", "lan", "home", "internal", "intranet", "private", "corp", "home.arpa" };

        static bool Under(string name, string suffix)
        {
            return name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)
                && (name.Length == suffix.Length || name[name.Length - suffix.Length - 1] == '.');
        }

        static bool PrivateReverse(string name)
        {
            string[] p = name.Split('.');
            int a;
            int b = -1;
            if (p.Length < 3 || !int.TryParse(p[p.Length - 3], NumberStyles.None, CultureInfo.InvariantCulture, out a)) return false;
            if (p.Length > 3) int.TryParse(p[p.Length - 4], NumberStyles.None, CultureInfo.InvariantCulture, out b);
            return a == 10 || a == 127 || (a == 192 && b == 168) || (a == 172 && b >= 16 && b < 32) || (a == 169 && b == 254) || (a == 100 && b >= 64 && b < 128);
        }

        public static bool Match(string name, ICollection<string> suffixes)
        {
            if (string.IsNullOrEmpty(name) || name.IndexOf('.') < 0) return true;
            if (Under(name, "in-addr.arpa")) return PrivateReverse(name);
            if (Under(name, "ip6.arpa")) return Under(name, "c.f.ip6.arpa") || Under(name, "d.f.ip6.arpa") || Under(name, "8.e.f.ip6.arpa");
            foreach (string s in Reserved)
            {
                if (Under(name, s)) return true;
            }
            if (suffixes == null) return false;
            foreach (string s in suffixes)
            {
                if (Under(name, s)) return true;
            }
            return false;
        }

        static void Add(HashSet<string> set, string suffix)
        {
            string s = (suffix ?? "").Trim().Trim('.').ToLowerInvariant();
            if (s.Length > 0) set.Add(s);
        }

        public static HashSet<string> Suffixes()
        {
            HashSet<string> set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                Add(set, IPGlobalProperties.GetIPGlobalProperties().DomainName);
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus == OperationalStatus.Up) Add(set, ni.GetIPProperties().DnsSuffix);
                }
            }
            catch (Exception)
            {
            }
            return set;
        }
    }

    internal sealed class DnsCache
    {
        const int Capacity = 2048;
        const int StaleSeconds = 3600;
        const int StaleTtl = 30;

        sealed class Entry
        {
            public byte[] Data;
            public long Stored;
            public long Expires;
        }

        readonly Dictionary<string, Entry> map = new Dictionary<string, Entry>(StringComparer.Ordinal);
        readonly object gate = new object();

        static long Now()
        {
            return Stopwatch.GetTimestamp() / Stopwatch.Frequency;
        }

        public byte[] Get(string key)
        {
            lock (gate)
            {
                Entry e;
                long now = Now();
                if (!map.TryGetValue(key, out e) || e.Expires <= now) return null;
                return DnsMsg.Aged(e.Data, now - e.Stored, 1);
            }
        }

        public byte[] Stale(string key)
        {
            lock (gate)
            {
                Entry e;
                if (!map.TryGetValue(key, out e) || Now() - e.Expires > StaleSeconds) return null;
                return DnsMsg.Aged(e.Data, uint.MaxValue, StaleTtl);
            }
        }

        public void Put(string key, byte[] data, int seconds)
        {
            Put(key, data, seconds, Now());
        }

        internal void Put(string key, byte[] data, int seconds, long now)
        {
            lock (gate)
            {
                if (map.Count >= Capacity && !map.ContainsKey(key)) Trim();
                Entry e = new Entry();
                e.Data = data;
                e.Stored = now;
                e.Expires = now + seconds;
                map[key] = e;
            }
        }

        public void Clear()
        {
            lock (gate)
            {
                map.Clear();
            }
        }

        void Trim()
        {
            List<KeyValuePair<string, Entry>> all = new List<KeyValuePair<string, Entry>>(map);
            all.Sort(delegate(KeyValuePair<string, Entry> x, KeyValuePair<string, Entry> y) { return x.Value.Expires.CompareTo(y.Value.Expires); });
            for (int i = 0; i < Capacity / 4; i++) map.Remove(all[i].Key);
        }
    }
}
