using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Text;

namespace EclipseConnection
{
    internal static class DnsMsg
    {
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

        public static int MinTtl(byte[] r)
        {
            if (r == null || r.Length < 12) return 0;
            int qd = Bin.U16(r, 4);
            int an = Bin.U16(r, 6);
            int p = 12;
            for (int i = 0; i < qd; i++)
            {
                p = SkipName(r, p);
                if (p < 0) return 60;
                p += 4;
            }
            long min = long.MaxValue;
            for (int i = 0; i < an; i++)
            {
                p = SkipName(r, p);
                if (p < 0 || p + 10 > r.Length) break;
                long ttl = Bin.U32(r, p + 4);
                if (ttl < min) min = ttl;
                p += 10 + Bin.U16(r, p + 8);
            }
            if (min == long.MaxValue) return 60;
            return (int)Math.Min(min, 86400);
        }

        public static List<IPAddress> Addresses(byte[] r, int qtype)
        {
            List<IPAddress> list = new List<IPAddress>();
            if (r == null || r.Length < 12) return list;
            int qd = Bin.U16(r, 4);
            int an = Bin.U16(r, 6);
            int p = 12;
            for (int i = 0; i < qd; i++)
            {
                p = SkipName(r, p);
                if (p < 0) return list;
                p += 4;
            }
            for (int i = 0; i < an; i++)
            {
                p = SkipName(r, p);
                if (p < 0 || p + 10 > r.Length) break;
                int type = Bin.U16(r, p);
                int rdlen = Bin.U16(r, p + 8);
                int data = p + 10;
                if (data + rdlen > r.Length) break;
                if (type == qtype && ((type == 1 && rdlen == 4) || (type == 28 && rdlen == 16)))
                {
                    byte[] a = new byte[rdlen];
                    Buffer.BlockCopy(r, data, a, 0, rdlen);
                    list.Add(new IPAddress(a));
                }
                p = data + rdlen;
            }
            return list;
        }
    }

    internal sealed class DnsCache
    {
        sealed class Entry
        {
            public byte[] Data;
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
                if (map.TryGetValue(key, out e))
                {
                    if (e.Expires > Now()) return e.Data;
                    map.Remove(key);
                }
            }
            return null;
        }

        public void Put(string key, byte[] data, int ttl)
        {
            if (ttl < 30) ttl = 30;
            if (ttl > 600) ttl = 600;
            lock (gate)
            {
                if (map.Count >= 2048)
                {
                    long now = Now();
                    List<string> dead = new List<string>();
                    foreach (KeyValuePair<string, Entry> kv in map)
                    {
                        if (kv.Value.Expires <= now) dead.Add(kv.Key);
                    }
                    foreach (string k in dead) map.Remove(k);
                    if (map.Count >= 2048) map.Clear();
                }
                Entry e = new Entry();
                e.Data = data;
                e.Expires = Now() + ttl;
                map[key] = e;
            }
        }
    }
}
