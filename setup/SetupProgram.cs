using System;

namespace EclipseConnection
{
    internal static class SetupProgram
    {
        [STAThread]
        static int Main(string[] args)
        {
            return Startup.Run(args, Quietly, delegate { return new SetupForm(Place.Current(), new Machine()); });
        }

        static int Quietly()
        {
            Log.Init("setup");
            try
            {
                Place at = Place.Current();
                Machine machine = new Machine();
                Found found = Found.Read(at, machine);
                SetupResult result = new Installer(at, machine, delegate { }).Run(found, !found.Any || found.Desktop);
                return result.Restart ? 2 : 0;
            }
            catch (Exception ex)
            {
                Log.Write(Lang.F("fail", ex.Message));
                return 1;
            }
        }
    }

    internal sealed class SetupForm : StageForm
    {
        readonly Place at;
        readonly IMachine machine;
        readonly Found found;
        readonly SetupKind kind;

        public SetupForm(Place at, IMachine machine) : base(Lang.F("set.title", Place.Product))
        {
            this.at = at;
            this.machine = machine;
            found = Found.Read(at, machine);
            kind = found.Kind(Release.Version);
            Sub.Text = Lang.F("set.version", Release.Version);
            Welcome();
            if (kind == SetupKind.Upgrade) Shown += delegate { Begin(); };
        }

        void Welcome()
        {
            Meters(false);
            string key = kind == SetupKind.Fresh ? "set.fresh" : kind == SetupKind.Upgrade ? "set.upgrade" : kind == SetupKind.Repair ? "set.repair" : "set.downgrade";
            Body.Set(Lang.F(key, found.VersionText, Release.Version), Theme.Text);
            Offer(Lang.T("set.desktop"), !found.Any || found.Desktop);
            string button = kind == SetupKind.Repair ? "btn.repair" : kind == SetupKind.Downgrade ? "btn.anyway" : kind == SetupKind.Upgrade ? "btn.update" : "btn.install";
            Buttons(Lang.T(button), Begin, Lang.T("btn.cancel"), Close);
        }

        void Begin()
        {
            if (Working) return;
            bool desktop = Choice.On;
            SetupResult result = null;
            Bar.Jump(0);
            Log.Init("setup");
            Work(delegate { result = new Installer(at, machine, Show).Run(found, desktop); }, delegate(Exception failure)
            {
                if (failure != null) Failed(failure);
                else Finished(result);
            });
        }

        void Failed(Exception failure)
        {
            string text = Lang.F("fail", failure.Message);
            Log.Write(text);
            Code = 1;
            Meters(false);
            Body.Set(found.Any ? text + "\n" + Lang.T("fail.kept") : text, Theme.Bad);
            Buttons(Lang.T("btn.retry"), Begin, Lang.T("btn.close"), Close);
        }

        void Finished(SetupResult result)
        {
            Code = result.Restart ? 2 : 0;
            Meters(false);
            string text = kind == SetupKind.Fresh ? Lang.T("done.fresh") : kind == SetupKind.Repair ? Lang.T("done.repair") : Lang.F("done.upgrade", Release.Version);
            Log.Write(text);
            if (result.Restart) text += "\n" + Lang.T("done.restart");
            else if (result.Warning.Length > 0) text += "\n" + result.Warning;
            Body.Set(text, result.Warning.Length > 0 ? Theme.Accent : Theme.Good);
            if (result.Restart || result.Relaunched) Buttons(Lang.T("btn.close"), Close, null, null);
            else Buttons(Lang.T("btn.open"), Open, Lang.T("btn.close"), Close);
        }

        void Open()
        {
            new Installer(at, machine, Show).Launch();
            Close();
        }
    }
}
