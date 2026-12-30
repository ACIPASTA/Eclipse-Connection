using System;
using System.Runtime.InteropServices;

namespace EclipseConnection
{
    [StructLayout(LayoutKind.Explicit, Size = 80)]
    internal struct DivertAddress
    {
        [FieldOffset(0)] public long Timestamp;
        [FieldOffset(8)] public uint Bits;
        [FieldOffset(12)] public uint Reserved;
        [FieldOffset(16)] public uint IfIdx;
        [FieldOffset(20)] public uint SubIfIdx;

        public bool Outbound
        {
            get { return (Bits & 0x20000u) != 0; }
            set { Bits = value ? (Bits | 0x20000u) : (Bits & ~0x20000u); }
        }

        public bool Impostor
        {
            get { return (Bits & 0x80000u) != 0; }
            set { Bits = value ? (Bits | 0x80000u) : (Bits & ~0x80000u); }
        }
    }

    internal static class Divert
    {
        public const string Dll = "WinDivert.dll";
        public const ulong FlagSniff = 1;
        public const ulong FlagRecvOnly = 4;
        public const int ShutdownRecv = 1;
        public const int ShutdownBoth = 3;
        public const int ParamQueueLength = 0;
        public const int ParamQueueTime = 1;

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi, SetLastError = true)]
        public static extern IntPtr WinDivertOpen(string filter, int layer, short priority, ulong flags);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool WinDivertRecv(IntPtr handle, [Out] byte[] packet, uint packetLen, out uint recvLen, out DivertAddress addr);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool WinDivertSend(IntPtr handle, byte[] packet, uint packetLen, out uint sendLen, ref DivertAddress addr);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool WinDivertShutdown(IntPtr handle, int how);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool WinDivertClose(IntPtr handle);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool WinDivertSetParam(IntPtr handle, int param, ulong value);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool WinDivertHelperCalcChecksums([In, Out] byte[] packet, uint packetLen, ref DivertAddress addr, ulong flags);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool WinDivertHelperCompileFilter(string filter, int layer, IntPtr obj, uint objLen, out IntPtr errorStr, out uint errorPos);
    }
}
