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
}
