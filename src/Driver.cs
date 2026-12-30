using System;
using System.Globalization;
using System.IO;
using Microsoft.Win32;

namespace EclipseConnection
{
    internal enum EntryState
    {
        Missing,
        Ready,
        Disabled,
        Leaving
    }

    internal static class DriverPolicy
    {
        public const string None = "none";
        public const string Watching = "watching";
        public const string Enforced = "enforced";
        const string AuditFile = "{784C4414-79F4-4C32-A6A5-F0FB42A51D0D}.cip";
        const string EnforceFile = "{8F9CB695-5D48-48D6-A329-7202B44607E3}.cip";

        public static string Judge(bool audit, bool enforce)
        {
            return enforce ? Enforced : audit ? Watching : None;
        }

        public static string State()
        {
            try
            {
                string dir = Path.Combine(Environment.SystemDirectory, "CodeIntegrity\\CiPolicies\\Active");
                return Judge(File.Exists(Path.Combine(dir, AuditFile)), File.Exists(Path.Combine(dir, EnforceFile)));
            }
            catch (Exception)
            {
                return None;
            }
        }
    }

    internal static class DriverEntry
    {
        const string KeyPath = "SYSTEM\\CurrentControlSet\\Services\\WinDivert";
        const int StartDisabled = 4;
        const int Attempts = 10;
        const int Pause = 400;

        public static bool Stuck(int error)
        {
            return error == 1058 || error == 1072;
        }

        static int Number(RegistryKey key, string name)
        {
            object v = key.GetValue(name);
            return v is int ? (int)v : 0;
        }

        internal static EntryState Judge(int start, int deleteFlag)
        {
            if (deleteFlag != 0) return EntryState.Leaving;
            return start == StartDisabled ? EntryState.Disabled : EntryState.Ready;
        }

        public static EntryState Read()
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(KeyPath))
                {
                    return key == null ? EntryState.Missing : Judge(Number(key, "Start"), Number(key, "DeleteFlag"));
                }
            }
            catch (Exception)
            {
                return EntryState.Ready;
            }
        }

        public static string Values()
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(KeyPath))
                {
                    if (key == null) return "";
                    return string.Format(CultureInfo.InvariantCulture, "Start={0} DeleteFlag={1}", Number(key, "Start"), Number(key, "DeleteFlag"));
                }
            }
            catch (Exception)
            {
                return "";
            }
        }

        public static void Remove()
        {
            if (Shell.Run("sc.exe", "delete WinDivert") == 0) Log.Write(Lang.T("log.driverentry"));
        }

        public static int Revive(int error, Func<EntryState> read, Action remove, Func<int> open, Action<int> wait)
        {
            bool removed = false;
            for (int i = 0; i < Attempts && Stuck(error); i++)
            {
                if (!removed && read() == EntryState.Disabled)
                {
                    removed = true;
                    remove();
                }
                else
                {
                    wait(Pause);
                }
                error = open();
            }
            return error;
        }
    }
}
