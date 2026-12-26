using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace EclipseConnection
{
    internal static class Quic
    {
        static readonly byte[] Salt = { 0x38, 0x76, 0x2c, 0xf7, 0xf5, 0x59, 0x34, 0xb3, 0x4d, 0x17, 0x9a, 0xe6, 0xa4, 0xc8, 0x0c, 0xad, 0xcc, 0xbb, 0x7f, 0x0a };

        public static bool IsInitial(byte[] b, int off, int len)
        {
            return len > 6 && (b[off] & 0xF0) == 0xC0 && Bin.U32(b, off + 1) == 1;
        }

        static byte[] Expand(byte[] secret, string label, int size)
        {
            byte[] name = Encoding.ASCII.GetBytes("tls13 " + label);
            byte[] info = new byte[name.Length + 5];
            info[1] = (byte)size;
            info[2] = (byte)name.Length;
            Buffer.BlockCopy(name, 0, info, 3, name.Length);
            info[info.Length - 1] = 1;
            using (HMACSHA256 mac = new HMACSHA256(secret))
            {
                byte[] full = mac.ComputeHash(info);
                Array.Resize(ref full, size);
                return full;
            }
        }

        internal static void Keys(byte[] id, out byte[] key, out byte[] iv, out byte[] mask)
        {
            byte[] secret;
            using (HMACSHA256 mac = new HMACSHA256(Salt)) secret = mac.ComputeHash(id);
            secret = Expand(secret, "client in", 32);
            key = Expand(secret, "quic key", 16);
            iv = Expand(secret, "quic iv", 12);
            mask = Expand(secret, "quic hp", 16);
        }

        static byte[] Blocks(byte[] key, byte[] input)
        {
            using (AesCryptoServiceProvider aes = new AesCryptoServiceProvider())
            {
                aes.Mode = CipherMode.ECB;
                aes.Padding = PaddingMode.None;
                aes.Key = key;
                using (ICryptoTransform t = aes.CreateEncryptor()) return t.TransformFinalBlock(input, 0, input.Length);
            }
        }

        public static long Number(byte[] b, ref int p, int end)
        {
            if (p >= end) return -1;
            int size = 1 << (b[p] >> 6);
            if (p + size > end) return -1;
            long v = b[p] & 0x3F;
            for (int i = 1; i < size; i++) v = (v << 8) | b[p + i];
            p += size;
            return v;
        }

        public static byte[] ReadId(byte[] b, int off, int len)
        {
            int size = b[off + 5];
            if (size == 0 || size > 20 || len < 7 + size) return null;
            byte[] id = new byte[size];
            Buffer.BlockCopy(b, off + 6, id, 0, size);
            return id;
        }

        public static byte[] Open(byte[] b, int off, int len, byte[] id)
        {
            int end = off + len;
            int p = off + 6 + id.Length;
            if (p >= end) return null;
            p += 1 + b[p];
            long token = Number(b, ref p, end);
            if (token < 0 || token > end - p) return null;
            p += (int)token;
            long size = Number(b, ref p, end);
            if (size < 20 || size > end - p) return null;
            byte[] key;
            byte[] iv;
            byte[] hp;
            Keys(id, out key, out iv, out hp);
            byte[] sample = new byte[16];
            Buffer.BlockCopy(b, p + 4, sample, 0, 16);
            byte[] mask = Blocks(hp, sample);
            int digits = ((b[off] ^ mask[0]) & 3) + 1;
            uint number = 0;
            for (int i = 0; i < digits; i++) number = (number << 8) | (uint)(b[p + i] ^ mask[1 + i]);
            for (int i = 0; i < 4; i++) iv[11 - i] ^= (byte)(number >> (8 * i));
            int count = (int)size - digits - 16;
            if (count <= 0) return null;
            byte[] stream = new byte[(count + 15) / 16 * 16];
            for (int i = 0; i < stream.Length; i += 16)
            {
                Buffer.BlockCopy(iv, 0, stream, i, 12);
                Bin.W32(stream, i + 12, (uint)(i / 16 + 2));
            }
            stream = Blocks(key, stream);
            byte[] plain = new byte[count];
            for (int i = 0; i < count; i++) plain[i] = (byte)(b[p + digits + i] ^ stream[i]);
            return plain;
        }
    }

    internal sealed class QuicHello
    {
        const int Limit = 8192;
        const int MaxPieces = 128;
        const int Record = 5;

        public readonly byte[] Id;
        public string Name;
        byte[] data = new byte[Record + Limit];
        List<int[]> pieces = new List<int[]>();
        int ready;

        public QuicHello(byte[] id)
        {
            Id = id;
        }

        public bool Started
        {
            get { return Name != null || (ready > 6 && data[Record] == 1 && data[Record + 4] == 3); }
        }

        public bool Partial
        {
            get
            {
                if (Name != null) return false;
                if (ready < 4) return pieces.Count > 0;
                return Started && ready < 4 + ((data[Record + 1] << 16) | Bin.U16(data, Record + 2));
            }
        }

        void Put(byte[] b, int from, int offset, int count)
        {
            if (count == 0 || offset + count > Limit || pieces.Count >= MaxPieces) return;
            Buffer.BlockCopy(b, from, data, Record + offset, count);
            pieces.Add(new int[] { offset, offset + count });
            bool grown = true;
            while (grown)
            {
                grown = false;
                for (int i = pieces.Count - 1; i >= 0; i--)
                {
                    if (pieces[i][0] > ready) continue;
                    if (pieces[i][1] > ready)
                    {
                        ready = pieces[i][1];
                        grown = true;
                    }
                    pieces.RemoveAt(i);
                }
            }
        }

        void Frames(byte[] b)
        {
            int p = 0;
            while (p < b.Length)
            {
                int type = b[p++];
                if (type == 0 || type == 1) continue;
                if (type == 6)
                {
                    long offset = Quic.Number(b, ref p, b.Length);
                    long count = Quic.Number(b, ref p, b.Length);
                    if (offset < 0 || offset > Limit || count < 0 || count > b.Length - p) return;
                    Put(b, p, (int)offset, (int)count);
                    p += (int)count;
                    continue;
                }
                if (type != 2 && type != 3) return;
                Quic.Number(b, ref p, b.Length);
                Quic.Number(b, ref p, b.Length);
                long ranges = Quic.Number(b, ref p, b.Length);
                long more = 1 + ranges * 2 + (type == 3 ? 3 : 0);
                while (more-- > 0)
                {
                    if (Quic.Number(b, ref p, b.Length) < 0) return;
                }
            }
        }

        public void Feed(byte[] plain)
        {
            if (Name != null || plain == null) return;
            Frames(plain);
            if (!Started) return;
            data[0] = 0x16;
            data[1] = 3;
            data[2] = 1;
            Bin.W16(data, 3, ready);
            int at;
            int size;
            if (!Tls.FindSni(data, 0, Record + ready, out at, out size)) return;
            Name = Tls.ReadHost(data, at, size);
            data = null;
            pieces = null;
        }
    }

    internal sealed class QuicNames
    {
        const int Capacity = 256;
        const int LifeSeconds = 60;

        sealed class Entry
        {
            public QuicHello Hello;
            public long Stamp;
        }

        readonly Dictionary<string, Entry> flows = new Dictionary<string, Entry>(StringComparer.Ordinal);
        readonly object gate = new object();

        void Trim(long now)
        {
            List<string> old = new List<string>();
            foreach (KeyValuePair<string, Entry> kv in flows)
            {
                if (now - kv.Value.Stamp > LifeSeconds) old.Add(kv.Key);
            }
            foreach (string key in old) flows.Remove(key);
            if (flows.Count >= Capacity) flows.Clear();
        }

        public string Read(string flow, byte[] b, int off, int len, out bool partial)
        {
            partial = false;
            lock (gate)
            {
                long now = Stopwatch.GetTimestamp() / Stopwatch.Frequency;
                Entry e;
                flows.TryGetValue(flow, out e);
                string known = e != null && now - e.Stamp <= LifeSeconds ? e.Hello.Name : null;
                if (!Quic.IsInitial(b, off, len)) return known;
                byte[] id = Quic.ReadId(b, off, len);
                if (id == null) return known;
                bool same = e != null && e.Hello.Id.Length == id.Length && Bin.Same(e.Hello.Id, 0, id, 0, id.Length);
                if (same && known != null)
                {
                    e.Stamp = now;
                    return known;
                }
                QuicHello hello = same ? e.Hello : new QuicHello(id);
                try
                {
                    hello.Feed(Quic.Open(b, off, len, id));
                }
                catch (Exception)
                {
                    return known;
                }
                if (!same)
                {
                    if (known != null && !hello.Started) return known;
                    if (flows.Count >= Capacity) Trim(now);
                    e = new Entry();
                    e.Hello = hello;
                    flows[flow] = e;
                }
                e.Stamp = now;
                partial = hello.Partial;
                return hello.Name;
            }
        }
    }
}
