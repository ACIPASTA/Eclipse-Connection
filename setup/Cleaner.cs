using System;
using System.Diagnostics;
using System.IO;

namespace EclipseConnection
{
    internal sealed class Cleaner
    {
        readonly Place at;
        readonly IMachine machine;
        readonly Action<double, string> report;
        readonly string self;

        public Cleaner(Place at, IMachine machine, string self, Action<double, string> report)
        {
            this.at = at;
            this.machine = machine;
            this.self = self;
            this.report = report;
        }

        static void Quietly(Action work)
        {
            try
            {
                work();
            }
            catch (Exception)
            {
            }
        }

        public void Run(bool keepSettings, string data)
        {
            report(0.1, Lang.T("gone.stop"));
            machine.RemoveService();
            machine.StopPrograms();
            report(0.35, Lang.T("gone.traces"));
            Quietly(machine.RemoveAutostart);
            Quietly(machine.RemoveFirewall);
            Quietly(delegate { machine.RemoveDriver(at.Target); });
            Quietly(delegate { File.Delete(at.MenuLink); });
            Quietly(delegate { File.Delete(at.DesktopLink); });
            report(0.6, Lang.T("gone.files"));
            Quietly(delegate { FileSwap.Sweep(at.Target); });
            foreach (string name in Place.OwnFiles)
            {
                string path = Path.Combine(at.Target, name);
                if (!string.Equals(path, self, StringComparison.OrdinalIgnoreCase)) FileSwap.Discard(path);
            }
            if (File.Exists(at.App)) throw new SetupException(Lang.F("fail.locked", at.App));
            report(0.85, Lang.T(keepSettings ? "gone.keep" : "gone.settings"));
            Quietly(delegate { Forget(data, keepSettings); });
            machine.Unregister();
        }

        internal static void Forget(string data, bool keepSettings)
        {
            if (string.IsNullOrEmpty(data) || !Directory.Exists(data)) return;
            if (!keepSettings)
            {
                Directory.Delete(data, true);
                return;
            }
            foreach (string file in Directory.GetFiles(data))
            {
                string path = file;
                if (!string.Equals(Path.GetFileName(path), "config.ini", StringComparison.OrdinalIgnoreCase)) Quietly(delegate { File.Delete(path); });
            }
        }

        internal static string LastCommand(string file, string dir)
        {
            string ping = Path.Combine(Environment.SystemDirectory, "ping.exe");
            return "/d /c \"(for /l %i in (1,1,30) do @if exist \"" + file + "\" (del /f /q \"" + file + "\" 2>nul & if exist \"" + file + "\" \"" + ping + "\" -n 2 127.0.0.1 >nul)) & rmdir \"" + dir + "\" 2>nul\"";
        }

        public static void Leave(string self, string dir)
        {
            string aside = self + ".old";
            for (int i = 1; File.Exists(aside); i++) aside = self + ".old" + i;
            try
            {
                File.Move(self, aside);
            }
            catch (Exception)
            {
                aside = self;
            }
            ProcessStartInfo psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"), LastCommand(aside, dir));
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.WorkingDirectory = Environment.SystemDirectory;
            using (Process.Start(psi))
            {
            }
        }
    }
}
