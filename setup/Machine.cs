using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;
using Microsoft.Win32;

namespace EclipseConnection
{
    internal interface IMachine
    {
        string RegisteredVersion();
        bool ServiceInstalled();
        void StopService();
        void StartService();
        void RemoveService();
        bool PanelOpen();
        void StopPrograms();
        void StopDriver(string folder);
        void RemoveDriver(string folder);
        void RemoveAutostart();
        void RemoveFirewall();
        void Link(string path, string target);
        void Register(Place at, string version, long bytes);
        void Unregister();
        void Launch(string exe);
    }

    internal sealed class Machine : IMachine
    {
        const string EntryPath = "SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\EclipseConnection";
        const string DriverPath = "SYSTEM\\CurrentControlSet\\Services\\WinDivert";
        const string ProcessName = "EclipseConnection";

        public string RegisteredVersion()
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(EntryPath))
                {
                    return key == null ? null : (key.GetValue("DisplayVersion") as string ?? "");
                }
            }
            catch (Exception)
            {
                return null;
            }
        }

        public bool ServiceInstalled()
        {
            return ServiceTools.Installed();
        }

        public void StopService()
        {
            ServiceTools.Stop();
        }

        public void StartService()
        {
            ServiceTools.Start();
        }

        public void RemoveService()
        {
            if (ServiceTools.Installed()) ServiceTools.Uninstall();
        }

        static bool Each(Func<Process, bool> visit)
        {
            bool any = false;
            int self = Process.GetCurrentProcess().Id;
            foreach (Process p in Process.GetProcessesByName(ProcessName))
            {
                using (p)
                {
                    try
                    {
                        if (p.Id != self && visit(p)) any = true;
                    }
                    catch (Exception)
                    {
                    }
                }
            }
            return any;
        }

        public bool PanelOpen()
        {
            return Each(delegate(Process p) { return p.SessionId != 0; });
        }

        public void StopPrograms()
        {
            Each(delegate(Process p)
            {
                p.Kill();
                return p.WaitForExit(5000);
            });
        }

        static bool OwnDriver(string folder)
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(DriverPath))
                {
                    string image = key == null ? null : key.GetValue("ImagePath") as string;
                    return !string.IsNullOrEmpty(image) && image.IndexOf(folder.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase) >= 0;
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        public void StopDriver(string folder)
        {
            if (!OwnDriver(folder) || Conflicts.Running().Length > 0) return;
            if (Shell.Run("sc.exe", "stop WinDivert") == 0) Thread.Sleep(500);
        }

        public void RemoveDriver(string folder)
        {
            if (!OwnDriver(folder) || Conflicts.Running().Length > 0) return;
            Shell.Run("sc.exe", "stop WinDivert");
            Shell.Run("sc.exe", "delete WinDivert");
        }

        public void RemoveAutostart()
        {
            Autostart.Disable();
        }

        public void RemoveFirewall()
        {
            if (Firewall.Present()) Firewall.Remove();
        }

        public void Link(string path, string target)
        {
            SystemCalls.CreateLink(path, target, Lang.T("link.text"));
        }

        public void Register(Place at, string version, long bytes)
        {
            using (RegistryKey key = Registry.LocalMachine.CreateSubKey(EntryPath))
            {
                key.SetValue("DisplayName", Place.Product);
                key.SetValue("Publisher", Place.Product);
                key.SetValue("DisplayIcon", at.App + ",0");
                key.SetValue("InstallLocation", at.Target);
                key.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture));
                key.SetValue("URLInfoAbout", "https://github.com/ACIPASTA/Eclipse-Connection");
                key.SetValue("UninstallString", "\"" + at.Uninstaller + "\"");
                key.SetValue("QuietUninstallString", "\"" + at.Uninstaller + "\" --quiet");
                key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                key.SetValue("EstimatedSize", (int)Math.Max(1, (bytes + 1023) / 1024), RegistryValueKind.DWord);
                key.SetValue("DisplayVersion", version);
            }
        }

        public void Unregister()
        {
            Registry.LocalMachine.DeleteSubKeyTree(EntryPath, false);
        }

        public void Launch(string exe)
        {
            ProcessStartInfo psi = new ProcessStartInfo(exe);
            psi.UseShellExecute = false;
            psi.WorkingDirectory = Path.GetDirectoryName(exe);
            using (Process.Start(psi))
            {
            }
        }
    }
}
