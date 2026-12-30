using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security;
using System.Security.Principal;
using System.ServiceProcess;
using System.Text;
using System.Threading;

namespace EclipseConnection
{
    internal static class Conflicts
    {
        static readonly string[] Known = { "goodbyedpi", "winws", "winws2" };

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
            return Lang.F("err.conflict", running);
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

    internal static class Remover
    {
        public const string FileName = "Uninstaller.exe";

        public static int Start(bool quiet)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(Path.Combine(Paths.AppDir, FileName), quiet ? "--quiet" : "");
                psi.UseShellExecute = false;
                psi.WorkingDirectory = Environment.SystemDirectory;
                using (Process p = Process.Start(psi))
                {
                    return 0;
                }
            }
            catch (Exception)
            {
                return 1;
            }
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
            x.Append("<RegistrationInfo><Description>").Append(SecurityElement.Escape(Lang.T("task.description"))).Append("</Description></RegistrationInfo>");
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
                if (rc != 0) throw new InvalidOperationException(Lang.F("err.task", output));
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
            if (rc != 0) throw new InvalidOperationException(Lang.F("err.service", output));
            Shell.Run("sc.exe", "description " + Name + " \"" + Lang.T("svc.description").Replace("\"", "'") + "\"");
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

    internal static class Firewall
    {
        const string RuleName = "Eclipse Connection LAN";

        public static void Ensure()
        {
            string output;
            string exe = Paths.Exe;
            if (Shell.Run("netsh.exe", "advfirewall firewall show rule name=\"" + RuleName + "\" verbose", out output) == 0 && Count(output, exe) >= 3) return;
            Remove();
            Add("UDP", "53", exe);
            Add("TCP", "53", exe);
            Add("TCP", "443", exe);
        }

        static int Count(string text, string part)
        {
            int n = 0;
            int i = 0;
            while ((i = text.IndexOf(part, i, StringComparison.OrdinalIgnoreCase)) >= 0)
            {
                n++;
                i += part.Length;
            }
            return n;
        }

        static void Add(string protocol, string port, string exe)
        {
            string output;
            int rc = Shell.Run("netsh.exe", "advfirewall firewall add rule name=\"" + RuleName + "\" dir=in action=allow protocol=" + protocol +
                " localport=" + port + " remoteip=localsubnet profile=private,domain program=\"" + exe + "\" enable=yes", out output);
            if (rc != 0) Log.Write(Lang.F("log.firewall", output));
        }

        public static bool Present()
        {
            return Shell.Run("netsh.exe", "advfirewall firewall show rule name=\"" + RuleName + "\"") == 0;
        }

        public static void Remove()
        {
            Shell.Run("netsh.exe", "advfirewall firewall delete rule name=\"" + RuleName + "\"");
        }
    }
}
