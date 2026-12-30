using System;
using System.IO;

namespace EclipseConnection
{
    internal static class RemoveProgram
    {
        [STAThread]
        static int Main(string[] args)
        {
            return Startup.Run(args, Quietly, delegate { return new RemoveForm(Place.Current(), new Machine(), Paths.Exe, Data()); });
        }

        static string Data()
        {
            return Paths.DataTrusted() ? Paths.Data : null;
        }

        static int Quietly()
        {
            try
            {
                Place at = Place.Current();
                new Cleaner(at, new Machine(), Paths.Exe, delegate { }).Run(false, Data());
                if (at.Holds(Paths.Exe)) Cleaner.Leave(Paths.Exe, at.Target);
                return 0;
            }
            catch (Exception)
            {
                return 1;
            }
        }
    }

    internal sealed class RemoveForm : StageForm
    {
        readonly Place at;
        readonly IMachine machine;
        readonly string self;
        readonly string data;

        public RemoveForm(Place at, IMachine machine, string self, string data) : base(Lang.F("gone.title", Place.Product))
        {
            this.at = at;
            this.machine = machine;
            this.self = self;
            this.data = data;
            Sub.Text = Lang.F("set.version", Release.Version);
            Meters(false);
            Body.Set(Lang.T("gone.ask"), Theme.Text);
            Offer(Lang.T("gone.choice"), false);
            Buttons(Lang.T("btn.remove"), Begin, Lang.T("btn.cancel"), Close);
        }

        void Begin()
        {
            if (Working) return;
            bool keep = Choice.On;
            Bar.Jump(0);
            Work(delegate { new Cleaner(at, machine, self, Show).Run(keep, data); }, delegate(Exception failure)
            {
                Meters(false);
                if (failure != null)
                {
                    Body.Set(Lang.F("gone.fail", failure.Message), Theme.Bad);
                    Buttons(Lang.T("btn.retry"), Begin, Lang.T("btn.close"), Close);
                    return;
                }
                Code = 0;
                Body.Set(Lang.T(keep ? "gone.done.keep" : "gone.done"), Theme.Good);
                Buttons(Lang.T("btn.close"), Close, null, null);
                FormClosed += delegate
                {
                    if (at.Holds(self)) Cleaner.Leave(self, at.Target);
                };
            });
        }
    }
}
