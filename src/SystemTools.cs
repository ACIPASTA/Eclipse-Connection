using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security;
using System.Security.Principal;
using System.ServiceProcess;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace EclipseConnection
{
    internal static class Conflicts
    {
        static readonly string[] Known = { "goodbyedpi", "winws" };

        public static string Running()
        {
            List<string> found = new List<string>();
            foreach (string name in Known)
            {
                Process[] list = Process.GetProcessesByName(name);
                if (list.Length > 0) found.Add(name + ".exe");
                foreach (Process p in list) p.Dispose();
            }
            return string.Join(", ", found.ToArray());
        }

        public static string Message(string running)
        {
            return running + " çalışıyor. İki DPI aracı aynı anda çakışır; önce onu kapatın.";
        }
    }

    internal static class Shell
    {
        public static int Run(string tool, string args, out string output)
        {
            output = "";
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, tool), args);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                using (Process p = Process.Start(psi))
                {
                    string stdout = p.StandardOutput.ReadToEnd();
                    string stderr = p.StandardError.ReadToEnd();
                    if (!p.WaitForExit(30000))
                    {
                        try
                        {
                            p.Kill();
                        }
                        catch (Exception)
                        {
                        }
                        return -1;
                    }
                    output = (stdout + " " + stderr).Trim();
                    return p.ExitCode;
                }
            }
            catch (Exception ex)
            {
                output = ex.Message;
                return -1;
            }
        }

        public static int Run(string tool, string args)
        {
            string ignored;
            return Run(tool, args, out ignored);
        }
    }

    internal static class Autostart
    {
        public const string TaskName = "EclipseConnection";

        public static bool Enabled()
        {
            return Shell.Run("schtasks.exe", "/Query /TN \"" + TaskName + "\"") == 0;
        }

        public static void Enable()
        {
            Paths.RequireProtectedLocation();
            string sid = WindowsIdentity.GetCurrent().User.Value;
            string exe = SecurityElement.Escape(Paths.Exe);
            StringBuilder x = new StringBuilder();
            x.Append("<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n");
            x.Append("<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">");
            x.Append("<RegistrationInfo><Description>Eclipse Connection paneli oturum açılışında tepside başlatır.</Description></RegistrationInfo>");
            x.Append("<Triggers><LogonTrigger><Enabled>true</Enabled><UserId>").Append(sid).Append("</UserId><Delay>PT3S</Delay></LogonTrigger></Triggers>");
            x.Append("<Principals><Principal id=\"Author\"><UserId>").Append(sid).Append("</UserId><LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals>");
            x.Append("<Settings><MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries><StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>");
            x.Append("<AllowHardTerminate>true</AllowHardTerminate><StartWhenAvailable>false</StartWhenAvailable><RunOnlyIfNetworkAvailable>false</RunOnlyIfNetworkAvailable>");
            x.Append("<IdleSettings><StopOnIdleEnd>false</StopOnIdleEnd><RestartOnIdle>false</RestartOnIdle></IdleSettings>");
            x.Append("<AllowStartOnDemand>true</AllowStartOnDemand><Enabled>true</Enabled><Hidden>false</Hidden><RunOnlyIfIdle>false</RunOnlyIfIdle><WakeToRun>false</WakeToRun>");
            x.Append("<ExecutionTimeLimit>PT0S</ExecutionTimeLimit><Priority>5</Priority></Settings>");
            x.Append("<Actions Context=\"Author\"><Exec><Command>").Append(exe).Append("</Command><Arguments>--autostart</Arguments></Exec></Actions>");
            x.Append("</Task>");
            string tmp = Path.Combine(Path.GetTempPath(), "eclipse-task-" + Guid.NewGuid().ToString("N") + ".xml");
            try
            {
                File.WriteAllText(tmp, x.ToString(), Encoding.Unicode);
                string output;
                int rc = Shell.Run("schtasks.exe", "/Create /TN \"" + TaskName + "\" /XML \"" + tmp + "\" /F", out output);
                if (rc != 0) throw new InvalidOperationException("Başlangıç görevi oluşturulamadı: " + output);
            }
            finally
            {
                try
                {
                    File.Delete(tmp);
                }
                catch (Exception)
                {
                }
            }
        }

        public static void Disable()
        {
            if (Enabled()) Shell.Run("schtasks.exe", "/Delete /TN \"" + TaskName + "\" /F");
        }
    }

    internal static class ServiceTools
    {
        public const string Name = "EclipseConnection";

        public static bool Installed()
        {
            try
            {
                using (ServiceController sc = new ServiceController(Name))
                {
                    GC.KeepAlive(sc.Status);
                    return true;
                }
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        public static bool Running()
        {
            try
            {
                using (ServiceController sc = new ServiceController(Name))
                {
                    ServiceControllerStatus s = sc.Status;
                    return s == ServiceControllerStatus.Running || s == ServiceControllerStatus.StartPending;
                }
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        public static void Install()
        {
            Paths.RequireProtectedLocation();
            string output;
            string bin = "\\\"" + Paths.Exe + "\\\" --service";
            int rc = Shell.Run("sc.exe", "create " + Name + " binPath= \"" + bin + "\" start= auto depend= BFE DisplayName= \"Eclipse Connection\"", out output);
            if (rc != 0) throw new InvalidOperationException("Servis oluşturulamadı: " + output);
            Shell.Run("sc.exe", "description " + Name + " \"Seçili uygulamalar için yerel DPI atlatma motoru\"");
            Shell.Run("sc.exe", "failure " + Name + " reset= 86400 actions= restart/3000/restart/5000/restart/15000");
            Start();
        }

        public static void Uninstall()
        {
            Stop();
            Shell.Run("sc.exe", "delete " + Name);
            for (int i = 0; i < 50 && Installed(); i++) Thread.Sleep(100);
        }

        public static void Start()
        {
            using (ServiceController sc = new ServiceController(Name))
            {
                if (sc.Status == ServiceControllerStatus.Stopped) sc.Start();
                sc.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(20));
            }
        }

        public static void Stop()
        {
            try
            {
                using (ServiceController sc = new ServiceController(Name))
                {
                    if (sc.Status != ServiceControllerStatus.Stopped && sc.Status != ServiceControllerStatus.StopPending) sc.Stop();
                    sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(20));
                }
            }
            catch (InvalidOperationException)
            {
            }
            catch (System.ServiceProcess.TimeoutException)
            {
            }
        }

        public static void Command(int code)
        {
            try
            {
                using (ServiceController sc = new ServiceController(Name))
                {
                    if (sc.Status == ServiceControllerStatus.Running) sc.ExecuteCommand(code);
                }
            }
            catch (Exception)
            {
            }
        }
    }

    internal static class Uninstaller
    {
        const string UninstallKey = "SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\EclipseConnection";

        public static int Run(bool quiet)
        {
            if (!quiet)
            {
                System.Windows.Forms.DialogResult answer = System.Windows.Forms.MessageBox.Show(
                    "Eclipse Connection bilgisayardan kaldırılsın mı?\n\nServis, başlangıç görevi, kısayollar ve ayarlar silinecek.",
                    "Eclipse Connection", System.Windows.Forms.MessageBoxButtons.YesNo, System.Windows.Forms.MessageBoxIcon.Question);
                if (answer != System.Windows.Forms.DialogResult.Yes) return 1;
            }
            if (ServiceTools.Installed()) ServiceTools.Uninstall();
            int self = Process.GetCurrentProcess().Id;
            foreach (Process p in Process.GetProcessesByName("EclipseConnection"))
            {
                try
                {
                    if (p.Id != self)
                    {
                        p.Kill();
                        p.WaitForExit(5000);
                    }
                }
                catch (Exception)
                {
                }
                finally
                {
                    p.Dispose();
                }
            }
            Autostart.Disable();
            if (OwnDriver() && Conflicts.Running().Length == 0 && Shell.Run("sc.exe", "stop WinDivert") == 0) Shell.Run("sc.exe", "delete WinDivert");
            string[] links =
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), "Eclipse Connection.lnk"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory), "Eclipse Connection.lnk")
            };
            foreach (string link in links)
            {
                try
                {
                    if (File.Exists(link)) File.Delete(link);
                }
                catch (Exception)
                {
                }
            }
            try
            {
                Registry.LocalMachine.DeleteSubKeyTree(UninstallKey, false);
            }
            catch (Exception)
            {
            }
            try
            {
                if (Directory.Exists(Paths.Data)) Directory.Delete(Paths.Data, true);
            }
            catch (Exception)
            {
            }
            string dir = Paths.AppDir.TrimEnd('\\');
            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles).TrimEnd('\\');
            bool installed = string.Equals(Path.GetFileName(dir), "Eclipse Connection", StringComparison.OrdinalIgnoreCase)
                && dir.StartsWith(programFiles + "\\", StringComparison.OrdinalIgnoreCase);
            if (installed)
            {
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"),
                        "/d /c ping -n 3 127.0.0.1 >nul & rmdir /s /q \"" + dir + "\"");
                    psi.UseShellExecute = false;
                    psi.CreateNoWindow = true;
                    psi.WorkingDirectory = Path.GetTempPath();
                    Process.Start(psi);
                }
                catch (Exception)
                {
                }
            }
            if (!quiet)
            {
                System.Windows.Forms.MessageBox.Show("Eclipse Connection kaldırıldı.", "Eclipse Connection",
                    System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Information);
            }
            return 0;
        }

        static bool OwnDriver()
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey("SYSTEM\\CurrentControlSet\\Services\\WinDivert"))
                {
                    string image = key == null ? null : key.GetValue("ImagePath") as string;
                    if (string.IsNullOrEmpty(image)) return false;
                    return image.IndexOf(Paths.AppDir.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase) >= 0;
                }
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
