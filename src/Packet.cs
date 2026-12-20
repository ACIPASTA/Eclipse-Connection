namespace EclipseConnection
{
    internal static class Bin
    {
        public static int U16(byte[] b, int o)
        {
            return (b[o] << 8) | b[o + 1];
        }

        public static uint U32(byte[] b, int o)
        {
            return ((uint)b[o] << 24) | ((uint)b[o + 1] << 16) | ((uint)b[o + 2] << 8) | b[o + 3];
        }

        public static void W16(byte[] b, int o, int v)
        {
            b[o] = (byte)(v >> 8);
            b[o + 1] = (byte)v;
        }

        public static void W32(byte[] b, int o, uint v)
        {
            b[o] = (byte)(v >> 24);
            b[o + 1] = (byte)(v >> 16);
            b[o + 2] = (byte)(v >> 8);
            b[o + 3] = (byte)v;
        }

        public static string Hex(byte[] b, int o, int n)
        {
            const string digits = "0123456789abcdef";
            char[] c = new char[n * 2];
            for (int i = 0; i < n; i++)
            {
                c[i * 2] = digits[b[o + i] >> 4];
                c[i * 2 + 1] = digits[b[o + i] & 15];
            }
            return new string(c);
        }

        public static bool Same(byte[] a, int ao, byte[] b, int bo, int n)
        {
            for (int i = 0; i < n; i++)
            {
                if (a[ao + i] != b[bo + i]) return false;
            }
            return true;
        }

        public static bool Zero(byte[] a, int o, int n)
        {
            for (int i = 0; i < n; i++)
            {
                if (a[o + i] != 0) return false;
            }
            return true;
        }
    }

    internal struct Pkt
    {
        public bool V6;
        public int Proto;
        public int L4;
        public int Data;
        public int DataLen;
        public int Total;

        public int AddrLen { get { return V6 ? 16 : 4; } }
        public int SrcAddr { get { return V6 ? 8 : 12; } }
        public int DstAddr { get { return V6 ? 24 : 16; } }
        public int TtlOffset { get { return V6 ? 7 : 8; } }

        public int SrcPort(byte[] b)
        {
            return Bin.U16(b, L4);
        }

        public int DstPort(byte[] b)
        {
            return Bin.U16(b, L4 + 2);
        }

        public static void SetTotal(byte[] b, bool v6, int total)
        {
            if (v6) Bin.W16(b, 4, total - 40);
            else Bin.W16(b, 2, total);
        }

        public static bool Parse(byte[] b, int len, out Pkt p)
        {
            p = new Pkt();
            if (len < 20) return false;
            int version = b[0] >> 4;
            int l3;
            int total;
            int proto;
            if (version == 4)
            {
                l3 = (b[0] & 15) * 4;
                total = Bin.U16(b, 2);
                if (l3 < 20 || total < l3 || total > len) return false;
                if ((Bin.U16(b, 6) & 0x3FFF) != 0) return false;
                proto = b[9];
                p.V6 = false;
            }
            else if (version == 6)
            {
                if (len < 40) return false;
                total = 40 + Bin.U16(b, 4);
                if (total > len) return false;
                proto = b[6];
                l3 = 40;
                while (proto == 0 || proto == 43 || proto == 60)
                {
                    if (l3 + 8 > total) return false;
                    int next = b[l3];
                    l3 += (b[l3 + 1] + 1) * 8;
                    proto = next;
                }
                if (proto == 44 || l3 > total) return false;
                p.V6 = true;
            }
            else
            {
                return false;
            }
            p.Proto = proto;
            p.L4 = l3;
            p.Total = total;
            int l4;
            if (proto == 6)
            {
                if (total < l3 + 20) return false;
                l4 = (b[l3 + 12] >> 4) * 4;
                if (l4 < 20 || total < l3 + l4) return false;
            }
            else if (proto == 17)
            {
                if (total < l3 + 8) return false;
                l4 = 8;
            }
            else
            {
                return false;
            }
            p.Data = l3 + l4;
            p.DataLen = total - p.Data;
            return true;
        }
    }
}
