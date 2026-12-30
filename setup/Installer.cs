using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;

namespace EclipseConnection
{
    internal enum SetupKind
    {
        Fresh,
        Upgrade,
        Repair,
        Downgrade
    }

    internal sealed class Found
    {
        public bool Any;
        public Version Version;
        public bool Service;
        public bool Panel;
        public bool Desktop;

        public string VersionText
        {
            get { return Version == null ? "?" : Version.ToString(3); }
        }

        public static Version Parse(string text)
        {
            Match m = Regex.Match(text ?? "", "^\\s*v?(\\d{1,4})\\.(\\d{1,4})\\.(\\d{1,4})");
            return m.Success ? new Version(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value)) : null;
        }

        public static Found Read(Place at, IMachine machine)
        {
            Found f = new Found();
            bool file = File.Exists(at.App);
            string registered = machine.RegisteredVersion();
            f.Service = machine.ServiceInstalled();
            f.Panel = machine.PanelOpen();
            f.Desktop = File.Exists(at.DesktopLink);
            f.Any = file || registered != null || f.Service;
            if (file) f.Version = Parse(FileVersionInfo.GetVersionInfo(at.App).ProductVersion);
            if (f.Version == null) f.Version = Parse(registered);
            return f;
        }

        public SetupKind Kind(string mine)
        {
            if (!Any) return SetupKind.Fresh;
            int order = Version == null ? -1 : Version.CompareTo(Parse(mine));
            return order < 0 ? SetupKind.Upgrade : order == 0 ? SetupKind.Repair : SetupKind.Downgrade;
        }
    }

    internal sealed class SetupResult
    {
        public bool Restart;
        public bool Relaunched;
        public string Warning = "";
    }

    internal sealed class Installer
    {
        readonly Place at;
        readonly IMachine machine;
        readonly Action<double, string> report;

        public Installer(Place at, IMachine machine, Action<double, string> report)
        {
            this.at = at;
            this.machine = machine;
            this.report = report;
        }

        void Step(double part, string text)
        {
            Log.Write(text);
            report(part, text);
        }

        public SetupResult Run(Found found, bool desktop)
        {
            SetupResult result = new SetupResult();
            Step(0.05, Lang.T("step.system"));
            string arch = Platform.Architecture();
            if (!Platform.RuntimeReady()) result.Restart = Platform.InstallRuntime(delegate(string text) { Step(0.12, text); });
            Step(0.25, Lang.T("step.files"));
            Apply(Payload.Read(arch), found, desktop, result);
            return result;
        }

        internal void Apply(List<PayloadFile> files, Found found, bool desktop, SetupResult result)
        {
            FileSwap swap = new FileSwap();
            bool created = false;
            try
            {
                Step(0.4, Lang.T("step.stop"));
                if (found.Service) machine.StopService();
                machine.StopPrograms();
                if (!Directory.Exists(at.Target))
                {
                    Directory.CreateDirectory(at.Target);
                    created = true;
                }
                List<PayloadFile> changed = files.FindAll(delegate(PayloadFile f)
                {
                    return !string.Equals(Payload.HashOf(Path.Combine(at.Target, f.Name)), f.Hash, StringComparison.OrdinalIgnoreCase);
                });
                if (found.Any)
                {
                    Step(0.55, Lang.F("step.remove", found.VersionText));
                    Retire(swap, files, changed);
                }
                Step(0.7, Lang.F("step.copy", Release.Version));
                foreach (PayloadFile f in changed) swap.Put(Path.Combine(at.Target, f.Name), f.Data);
                Step(0.85, Lang.T("step.links"));
                machine.Link(at.MenuLink, at.App);
                if (desktop) machine.Link(at.DesktopLink, at.App);
                else if (File.Exists(at.DesktopLink)) File.Delete(at.DesktopLink);
                long bytes = 0;
                foreach (PayloadFile f in files) bytes += f.Data.Length;
                machine.Register(at, Release.Version, bytes);
                swap.Commit();
            }
            catch (Exception)
            {
                swap.Undo();
                if (created) RemoveEmpty(at.Target);
                Recover(found);
                throw;
            }
            if (result.Restart) return;
            if (found.Service)
            {
                Step(0.95, Lang.T("step.service"));
                try
                {
                    machine.StartService();
                }
                catch (Exception ex)
                {
                    result.Warning = Lang.F("warn.service", ex.Message);
                    Log.Write(result.Warning);
                }
            }
            if (found.Panel) result.Relaunched = Launch();
        }

        void Retire(FileSwap swap, List<PayloadFile> files, List<PayloadFile> changed)
        {
            bool driver = false;
            List<string> old = new List<string>();
            foreach (string name in Place.OwnFiles)
            {
                string path = Path.Combine(at.Target, name);
                if (!File.Exists(path)) continue;
                bool kept = files.Exists(delegate(PayloadFile f) { return f.Name == name; }) && !changed.Exists(delegate(PayloadFile f) { return f.Name == name; });
                if (kept) continue;
                old.Add(path);
                if (name.EndsWith(".sys", StringComparison.OrdinalIgnoreCase)) driver = true;
            }
            if (driver) machine.StopDriver(at.Target);
            foreach (string path in old) swap.Retire(path);
        }

        static void RemoveEmpty(string dir)
        {
            try
            {
                Directory.Delete(dir, false);
            }
            catch (Exception)
            {
            }
        }

        void Recover(Found found)
        {
            try
            {
                if (found.Service) machine.StartService();
            }
            catch (Exception ex)
            {
                Log.Write(ex.Message);
            }
            if (found.Panel) Launch();
        }

        public bool Launch()
        {
            try
            {
                if (!File.Exists(at.App)) return false;
                machine.Launch(at.App);
                return true;
            }
            catch (Exception ex)
            {
                Log.Write(ex.Message);
                return false;
            }
        }
    }
}
