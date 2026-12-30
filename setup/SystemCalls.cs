using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
using System.Text;

[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

namespace EclipseConnection
{
    internal static class SystemCalls
    {
        const uint SearchSystem32 = 0x800;
        const int DelayUntilReboot = 4;
        static readonly Guid GenericVerify = new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");

        [StructLayout(LayoutKind.Sequential)]
        struct TrustFile
        {
            public uint Size;
            public IntPtr Path;
            public IntPtr File;
            public IntPtr Subject;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct TrustData
        {
            public uint Size;
            public IntPtr PolicyData;
            public IntPtr SipData;
            public uint Ui;
            public uint Revocation;
            public uint Choice;
            public IntPtr File;
            public uint Action;
            public IntPtr State;
            public IntPtr Url;
            public uint Flags;
            public uint Context;
            public IntPtr Settings;
        }

        [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
        class ShellLink
        {
        }

        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
        interface IShellLink
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder file, int size, IntPtr data, uint flags);
            void GetIDList(out IntPtr list);
            void SetIDList(IntPtr list);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder text, int size);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string text);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder dir, int size);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string dir);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder args, int size);
            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string args);
            void GetHotkey(out short key);
            void SetHotkey(short key);
            void GetShowCmd(out int show);
            void SetShowCmd(int show);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int size, out int index);
            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string path, int index);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string path, uint reserved);
            void Resolve(IntPtr window, uint flags);
            void SetPath([MarshalAs(UnmanagedType.LPWStr)] string file);
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool MoveFileEx(string from, string to, int flags);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool SetDefaultDllDirectories(uint flags);

        [DllImport("wintrust.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern int WinVerifyTrust(IntPtr window, ref Guid action, ref TrustData data);

        public static void SystemLibrariesOnly()
        {
            try
            {
                Win32.SetDllDirectory("");
                SetDefaultDllDirectories(SearchSystem32);
            }
            catch (EntryPointNotFoundException)
            {
            }
        }

        public static void DeleteAtRestart(string path)
        {
            MoveFileEx(path, null, DelayUntilReboot);
        }

        static uint Verify(ref TrustData data)
        {
            Guid action = GenericVerify;
            return unchecked((uint)WinVerifyTrust(new IntPtr(-1), ref action, ref data));
        }

        public static bool Signed(string path)
        {
            TrustFile file = new TrustFile();
            file.Size = (uint)Marshal.SizeOf(typeof(TrustFile));
            file.Path = Marshal.StringToHGlobalUni(path);
            IntPtr block = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(TrustFile)));
            try
            {
                Marshal.StructureToPtr(file, block, false);
                TrustData data = new TrustData();
                data.Size = (uint)Marshal.SizeOf(typeof(TrustData));
                data.Ui = 2;
                data.Choice = 1;
                data.File = block;
                data.Action = 1;
                bool good = Verify(ref data) == 0;
                data.Action = 2;
                Verify(ref data);
                return good;
            }
            finally
            {
                Marshal.FreeHGlobal(block);
                Marshal.FreeHGlobal(file.Path);
            }
        }

        public static bool SignedByMicrosoft(string path)
        {
            if (!Signed(path)) return false;
            using (X509Certificate2 c = new X509Certificate2(X509Certificate.CreateFromSignedFile(path)))
            {
                foreach (string part in c.Subject.Split(','))
                {
                    if (part.Trim() == "O=Microsoft Corporation") return true;
                }
                return false;
            }
        }

        public static void CreateLink(string path, string target, string text)
        {
            object link = new ShellLink();
            try
            {
                IShellLink l = (IShellLink)link;
                l.SetPath(target);
                l.SetWorkingDirectory(Path.GetDirectoryName(target));
                l.SetIconLocation(target, 0);
                l.SetDescription(text);
                ((System.Runtime.InteropServices.ComTypes.IPersistFile)link).Save(path, true);
            }
            finally
            {
                Marshal.FinalReleaseComObject(link);
            }
        }
    }
}
