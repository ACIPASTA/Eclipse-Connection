using System;
using System.Collections.Generic;
using System.Text;

namespace EclipseConnection
{
    internal static class Tls
    {
        public static bool IsClientHello(byte[] b, int off, int len)
        {
            return len > 6 && b[off] == 0x16 && b[off + 1] == 0x03 && b[off + 5] == 0x01;
        }

        public static bool FindSni(byte[] b, int off, int len, out int hostOffset, out int hostLength)
        {
            hostOffset = -1;
            hostLength = 0;
            int end = off + len;
            int p = off + 9 + 2 + 32;
            if (p + 1 > end) return false;
            p += 1 + b[p];
            if (p + 2 > end) return false;
            p += 2 + Bin.U16(b, p);
            if (p + 1 > end) return false;
            p += 1 + b[p];
            if (p + 2 > end) return false;
            int extEnd = p + 2 + Bin.U16(b, p);
            p += 2;
            if (extEnd > end) extEnd = end;
            while (p + 4 <= extEnd)
            {
                int type = Bin.U16(b, p);
                int size = Bin.U16(b, p + 2);
                p += 4;
                if (type == 0)
                {
                    if (p + 5 > end) return false;
                    int nameType = b[p + 2];
                    int nameLen = Bin.U16(b, p + 3);
                    if (nameType != 0 || nameLen == 0 || p + 5 + nameLen > end) return false;
                    hostOffset = p + 5 - off;
                    hostLength = nameLen;
                    return true;
                }
                p += size;
            }
            return false;
        }

        public static string ReadHost(byte[] b, int start, int length)
        {
            return Encoding.ASCII.GetString(b, start, length).ToLowerInvariant();
        }

        public static byte[] DecoyName(int length, Random rnd)
        {
            const string letters = "abcdefghijklmnopqrstuvwxyz";
            string tail = length >= 13 ? ".google.com" : length >= 5 ? ".com" : "";
            char[] name = new char[length];
            for (int i = 0; i < length; i++)
            {
                int t = i - (length - tail.Length);
                name[i] = t >= 0 ? tail[t] : letters[rnd.Next(letters.Length)];
            }
            return Encoding.ASCII.GetBytes(name);
        }

        public static byte[] Mirror(byte[] b, int off, int len, int hostOffset, int hostLength, Random rnd)
        {
            byte[] m = new byte[len];
            Buffer.BlockCopy(b, off, m, 0, len);
            lock (rnd)
            {
                if (IsClientHello(b, off, len) && len >= 43) Fill(rnd, m, 11, 32);
                if (hostOffset >= 0 && hostLength > 0 && hostOffset + hostLength <= len)
                {
                    Buffer.BlockCopy(DecoyName(hostLength, rnd), 0, m, hostOffset, hostLength);
                }
            }
            return m;
        }

        public static byte[] BuildFakeClientHello(string host)
        {
            Random rnd = new Random();
            byte[] name = Encoding.ASCII.GetBytes(host);
            List<byte> ext = new List<byte>();
            List<byte> sni = new List<byte>();
            Put16(sni, name.Length + 3);
            sni.Add(0);
            Put16(sni, name.Length);
            sni.AddRange(name);
            AddExt(ext, 0x0000, sni.ToArray());
            AddExt(ext, 0x0017, new byte[0]);
            AddExt(ext, 0xff01, new byte[] { 0 });
            AddExt(ext, 0x000a, new byte[] { 0, 6, 0, 0x1d, 0, 0x17, 0, 0x18 });
            AddExt(ext, 0x000b, new byte[] { 1, 0 });
            AddExt(ext, 0x0023, new byte[0]);
            AddExt(ext, 0x0010, new byte[] { 0, 12, 2, 0x68, 0x32, 8, 0x68, 0x74, 0x74, 0x70, 0x2f, 0x31, 0x2e, 0x31 });
            AddExt(ext, 0x0005, new byte[] { 1, 0, 0, 0, 0 });
            AddExt(ext, 0x000d, new byte[] { 0, 16, 4, 3, 8, 4, 4, 1, 5, 3, 8, 5, 5, 1, 8, 6, 6, 1 });
            AddExt(ext, 0x0012, new byte[0]);
            byte[] share = new byte[38];
            share[1] = 36;
            share[3] = 0x1d;
            share[5] = 32;
            Fill(rnd, share, 6, 32);
            AddExt(ext, 0x0033, share);
            AddExt(ext, 0x002d, new byte[] { 1, 1 });
            AddExt(ext, 0x002b, new byte[] { 4, 3, 4, 3, 3 });
            int[] suites = { 0x1301, 0x1302, 0x1303, 0xc02b, 0xc02f, 0xc02c, 0xc030, 0xcca9, 0xcca8, 0xc013, 0xc014, 0x009c, 0x009d, 0x002f, 0x0035, 0x000a };
            int fixedLen = 2 + 32 + 1 + 32 + 2 + suites.Length * 2 + 2 + 2;
            int record = 5 + 4 + fixedLen + ext.Count;
            if (record + 4 <= 517)
            {
                AddExt(ext, 0x0015, new byte[517 - record - 4]);
            }
            List<byte> body = new List<byte>();
            body.Add(3);
            body.Add(3);
            byte[] random = new byte[32];
            Fill(rnd, random, 0, 32);
            body.AddRange(random);
            body.Add(32);
            byte[] session = new byte[32];
            Fill(rnd, session, 0, 32);
            body.AddRange(session);
            Put16(body, suites.Length * 2);
            foreach (int s in suites) Put16(body, s);
            body.Add(1);
            body.Add(0);
            Put16(body, ext.Count);
            body.AddRange(ext);
            List<byte> outp = new List<byte>();
            outp.Add(0x16);
            outp.Add(3);
            outp.Add(1);
            Put16(outp, body.Count + 4);
            outp.Add(1);
            outp.Add(0);
            Put16(outp, body.Count);
            outp.AddRange(body);
            return outp.ToArray();
        }

        static void AddExt(List<byte> list, int type, byte[] data)
        {
            Put16(list, type);
            Put16(list, data.Length);
            list.AddRange(data);
        }

        static void Put16(List<byte> list, int v)
        {
            list.Add((byte)(v >> 8));
            list.Add((byte)v);
        }

        static void Fill(Random rnd, byte[] b, int off, int n)
        {
            for (int i = 0; i < n; i++) b[off + i] = (byte)rnd.Next(256);
        }
    }

    internal static class Http
    {
        const int HeadLimit = 4096;

        public static bool IsRequest(byte[] b, int off, int len)
        {
            if (len <= 16) return false;
            uint word = Bin.U32(b, off);
            return word == 0x47455420u || word == 0x504F5354u || word == 0x48454144u;
        }

        public static bool FindHost(byte[] b, int off, int len, out int hostOffset, out int hostLength)
        {
            hostOffset = -1;
            hostLength = 0;
            int end = off + Math.Min(len, HeadLimit);
            for (int i = off; i + 7 < end; i++)
            {
                if (b[i] != 10) continue;
                if (b[i + 1] == 13 || b[i + 1] == 10) return false;
                if ((b[i + 1] | 32) != 'h' || (b[i + 2] | 32) != 'o' || (b[i + 3] | 32) != 's' || (b[i + 4] | 32) != 't' || b[i + 5] != ':') continue;
                int s = i + 6;
                while (s < end && (b[s] == ' ' || b[s] == 9)) s++;
                int e = s;
                while (e < end && b[e] > 32 && b[e] != ':') e++;
                if (e == s || e >= end) return false;
                hostOffset = s - off;
                hostLength = e - s;
                return true;
            }
            return false;
        }

        public static byte[] BuildFakeRequest(string host)
        {
            return Encoding.ASCII.GetBytes("GET / HTTP/1.1\r\nHost: " + host + "\r\nUser-Agent: Mozilla/5.0\r\nAccept: */*\r\nConnection: keep-alive\r\n\r\n");
        }
    }
}
