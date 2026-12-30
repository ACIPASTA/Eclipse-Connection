using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using Microsoft.Win32;

namespace EclipseConnection
{
    internal static class Platform
    {
        const int MinimumRelease = 461808;
        const string RuntimeUrl = "https://go.microsoft.com/fwlink/?linkid=2088631";
        const string RuntimeFile = "ndp48-x86-x64-allos-enu.exe";

        public static string Architecture()
        {
            string value = null;
            using (RegistryKey key = Registry.LocalMachine.OpenSubKey("SYSTEM\\CurrentControlSet\\Control\\Session Manager\\Environment"))
            {
                if (key != null) value = key.GetValue("PROCESSOR_ARCHITECTURE") as string;
            }
            return Folder(string.IsNullOrEmpty(value) ? Environment.GetEnvironmentVariable("PROCESSOR_ARCHITECTURE") : value);
        }

        internal static string Folder(string value)
        {
            string v = (value ?? "").Trim().ToUpperInvariant();
            if (v == "AMD64") return "x64";
            if (v == "X86") return "x86";
            throw new SetupException(v == "ARM64" ? Lang.T("fail.arm64") : Lang.F("fail.arch", v));
        }

        static int Release()
        {
            using (RegistryKey key = Registry.LocalMachine.OpenSubKey("SOFTWARE\\Microsoft\\NET Framework Setup\\NDP\\v4\\Full"))
            {
                object v = key == null ? null : key.GetValue("Release");
                return v is int ? (int)v : 0;
            }
        }

        public static bool RuntimeReady()
        {
            return Release() >= MinimumRelease;
        }

        public static bool InstallRuntime(Action<string> status)
        {
            Paths.EnsureData();
            string file = Path.Combine(Paths.Data, RuntimeFile);
            try
            {
                status(Lang.T("net.download"));
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
                using (WebClient client = new WebClient())
                {
                    client.Headers.Add("User-Agent", "EclipseConnection-Setup");
                    client.DownloadFile(RuntimeUrl, file);
                }
                if (!SystemCalls.SignedByMicrosoft(file)) throw new SetupException(Lang.T("net.badsig"));
                status(Lang.T("net.installing"));
                ProcessStartInfo psi = new ProcessStartInfo(file, "/q /norestart");
                psi.UseShellExecute = false;
                psi.WorkingDirectory = Environment.SystemDirectory;
                int code;
                using (Process p = Process.Start(psi))
                {
                    p.WaitForExit();
                    code = p.ExitCode;
                }
                bool restart = code == 3010 || code == 1641;
                if (code != 0 && !restart) throw new SetupException(Lang.F("net.failed", code));
                if (!RuntimeReady()) throw new SetupException(Lang.T("net.missing"));
                return restart;
            }
            finally
            {
                try
                {
                    File.Delete(file);
                }
                catch (Exception)
                {
                }
            }
        }
    }
}
