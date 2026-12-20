using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace EclipseConnection
{
    internal sealed class StrategyPage : PageBase
    {
        readonly TextLabel heading = new TextLabel("Yöntemler", Theme.Font(13f, true), Theme.Text);
        readonly TextLabel info = new TextLabel("", Theme.Font(8.75f, false), Theme.Muted);
        readonly Panel list = ScrollHost();
        readonly List<StrategyRow> rows = new List<StrategyRow>();
        readonly FlatButton test = new FlatButton("Tümünü test et", true);
        readonly FlatButton custom = new FlatButton("Özel yöntem…", false);

        public StrategyPage(Controller ctl) : base(ctl)
        {
            info.Flags = TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis;
            foreach (Strategy s in Strategy.All(ctl.Config))
            {
                StrategyRow row = new StrategyRow(s);
                row.Click += delegate(object sender, EventArgs e)
                {
                    if (Ctl.Busy) return;
                    string id = ((StrategyRow)sender).Item.Id;
                    if (Ctl.Config.Strategy == id) return;
                    Ctl.Config.Strategy = id;
                    Ctl.Notice = "";
                    Ctl.Save(true);
                };
                rows.Add(row);
                list.Controls.Add(row);
            }
            test.Click += delegate { Ctl.AutoTest(); };
            custom.Click += delegate
            {
                using (CustomDialog d = new CustomDialog(Ctl.Config.Custom))
                {
                    if (d.ShowDialog(FindForm()) != DialogResult.OK) return;
                    Ctl.Config.Custom = d.Result;
                    Ctl.Config.Strategy = "custom";
                    Ctl.Save(true);
                }
            };
            Controls.AddRange(new Control[] { heading, info, list, test, custom });
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            int w = ClientSize.Width;
            heading.SetBounds(0, 0, w, Theme.S(30));
            info.SetBounds(0, Theme.S(32), w, Theme.S(36));
            int footer = test.Height + Theme.S(12);
            list.SetBounds(0, Theme.S(74), w, ClientSize.Height - Theme.S(74) - footer);
            int half = (w - Theme.S(10)) / 2;
            test.SetBounds(0, ClientSize.Height - test.Height, half, test.Height);
            custom.SetBounds(half + Theme.S(10), ClientSize.Height - custom.Height, w - half - Theme.S(10), custom.Height);
            Stack(list, rows.ConvertAll<Control>(delegate(StrategyRow r) { return r; }), 0);
        }

        public override void Sync()
        {
            AppConfig cfg = Ctl.Config;
            Isp isp = Isp.Find(cfg.Isp);
            string text = isp.Name + " için önerilen yöntem işaretli. ";
            text += cfg.Tested.Length > 0 ? "Son test: " + cfg.Tested + "." : "Test, bağlantında çalışanları bulup en iyisini seçer.";
            info.Set(text, Theme.Muted);
            foreach (StrategyRow row in rows)
            {
                if (row.Item.Id == "custom") row.Item = Strategy.FromCustom(cfg.Custom);
                row.Selected = cfg.Strategy == row.Item.Id;
                row.Recommended = isp.Recommended == row.Item.Id;
                row.Best = cfg.Best == row.Item.Id;
                row.Result = cfg.TestFor(row.Item.Id);
                row.Enabled = !Ctl.Busy;
                row.Invalidate();
            }
            test.Enabled = !Ctl.Busy;
            test.Text = Ctl.Testing ? "Test ediliyor…" : "Tümünü test et";
            custom.Enabled = !Ctl.Busy;
        }
    }

    internal sealed class AppsPage : PageBase
    {
        readonly TextLabel heading = new TextLabel("Programlar", Theme.Font(13f, true), Theme.Text);
        readonly TextLabel info = new TextLabel("Yalnızca listedeki programların bağlantıları işlenir. Diğer uygulamalar ve oyunlar hiç etkilenmez.", Theme.Font(8.75f, false), Theme.Muted);
        readonly Panel list = ScrollHost();
        readonly List<TargetRow> rows = new List<TargetRow>();
        readonly FlatButton add = new FlatButton("Program ekle…", true);
        readonly FlatButton roblox = new FlatButton("Roblox ekle", false);
        int builtFor = -1;

        public AppsPage(Controller ctl) : base(ctl)
        {
            info.Flags = TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis;
            add.Click += delegate
            {
                using (AppDialog d = new AppDialog())
                {
                    if (d.ShowDialog(FindForm()) != DialogResult.OK) return;
                    Ctl.Config.Targets.Add(d.Result);
                    Ctl.Save(true);
                }
            };
            roblox.Click += delegate
            {
                if (HasRoblox()) return;
                Ctl.Config.Targets.Add(TargetApp.Roblox());
                Ctl.Save(true);
            };
            Controls.AddRange(new Control[] { heading, info, list, add, roblox });
        }

        bool HasRoblox()
        {
            foreach (TargetApp t in Ctl.Config.Targets)
            {
                if (string.Equals(t.Name, "Roblox", StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        void Rebuild()
        {
            list.SuspendLayout();
            foreach (TargetRow r in rows) r.Dispose();
            rows.Clear();
            list.Controls.Clear();
            foreach (TargetApp app in Ctl.Config.Targets)
            {
                TargetRow row = new TargetRow(app);
                row.Switch.Toggled += delegate(object sender, EventArgs e)
                {
                    TargetRow owner = (TargetRow)((Control)sender).Parent;
                    owner.App.Enabled = owner.Switch.On;
                    owner.Invalidate();
                    Ctl.Save(true);
                };
                row.RemoveClicked += delegate(object sender, EventArgs e)
                {
                    TargetRow owner = (TargetRow)sender;
                    Ctl.Config.Targets.Remove(owner.App);
                    Ctl.Save(true);
                };
                rows.Add(row);
                list.Controls.Add(row);
            }
            list.ResumeLayout();
            builtFor = Signature();
            PerformLayout();
        }

        int Signature()
        {
            int h = Ctl.Config.Targets.Count;
            foreach (TargetApp t in Ctl.Config.Targets) h = h * 31 + t.GetHashCode();
            return h;
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            int w = ClientSize.Width;
            heading.SetBounds(0, 0, w, Theme.S(30));
            info.SetBounds(0, Theme.S(32), w, Theme.S(36));
            int footer = add.Height + Theme.S(12);
            list.SetBounds(0, Theme.S(74), w, ClientSize.Height - Theme.S(74) - footer);
            int half = (w - Theme.S(10)) / 2;
            add.SetBounds(0, ClientSize.Height - add.Height, half, add.Height);
            roblox.SetBounds(half + Theme.S(10), ClientSize.Height - roblox.Height, w - half - Theme.S(10), roblox.Height);
            Stack(list, rows.ConvertAll<Control>(delegate(TargetRow r) { return r; }), Theme.S(6));
        }

        public override void Sync()
        {
            if (builtFor != Signature()) Rebuild();
            foreach (TargetRow row in rows)
            {
                row.Switch.On = row.App.Enabled;
                row.Switch.Enabled = !Ctl.Busy;
            }
            add.Enabled = !Ctl.Busy;
            roblox.Enabled = !Ctl.Busy && !HasRoblox();
        }
    }

    internal sealed class SettingsPage : PageBase
    {
        readonly Panel host = ScrollHost();
        readonly List<Control> items = new List<Control>();
        readonly ToggleSwitch autostart = new ToggleSwitch();
        readonly ToggleSwitch hidden = new ToggleSwitch();
        readonly ToggleSwitch autoconnect = new ToggleSwitch();
        readonly ToggleSwitch service = new ToggleSwitch();
        readonly Selector dns = new Selector("", true);
        readonly ToggleSwitch dnsAll = new ToggleSwitch();
        readonly ToggleSwitch quic = new ToggleSwitch();
        readonly ToggleSwitch voice = new ToggleSwitch();
        readonly ToggleSwitch everywhere = new ToggleSwitch();
        readonly FlatButton log = new FlatButton("Göster", false);
        readonly FlatButton folder = new FlatButton("Aç", false);

        public SettingsPage(Controller ctl) : base(ctl)
        {
            dns.Width = Theme.S(170);
            foreach (DohProvider p in DohProvider.All) dns.Add(p.Id, p.Name);
            dns.Add("off", "Kapalı");
            log.Size = new Size(Theme.S(84), Theme.S(32));
            folder.Size = new Size(Theme.S(84), Theme.S(32));
            items.Add(new SectionLabel("Başlangıç"));
            items.Add(new SettingRow("Windows ile başlat", "Oturum açıldığında tepside açılır", autostart));
            items.Add(new SettingRow("Tepside sessiz başlat", "Açılışta paneli göstermez", hidden));
            items.Add(new SettingRow("Korumayı otomatik aç", "Uygulama başlarken koruma açılır", autoconnect));
            items.Add(new SettingRow("Windows servisi olarak çalıştır", "Tek tıkla kurulur, oturum açmadan önce bile çalışır", service));
            items.Add(new SectionLabel("Ağ"));
            items.Add(new SettingRow("Güvenli DNS (DoH)", "Hedef alan adlarını şifreli DNS ile çözer", dns));
            items.Add(new SettingRow("Tüm DNS sorgularını şifrele", "Kapalıyken yalnızca hedef alan adları", dnsAll));
            items.Add(new SettingRow("QUIC'i engelle", "Hedef programlar kararlı TCP'ye geçer", quic));
            items.Add(new SettingRow("Ses bağlantısı koruması", "Sesli sohbet bağlanmıyorsa açın", voice));
            items.Add(new SettingRow("Tarayıcılarda da uygula", "Hedef alan adları her programda açılır", everywhere));
            items.Add(new SectionLabel("Bakım"));
            items.Add(new SettingRow("Günlük kayıtları", "Sorun giderme için son olaylar", log));
            items.Add(new SettingRow("Ayar klasörü", "Yapılandırma ve günlük dosyaları", folder));
            items.Add(new SettingRow("Eclipse Connection " + Program.Version, "MIT lisanslı açık kaynak · WinDivert 2.2.2", null));
            foreach (Control c in items) host.Controls.Add(c);
            autostart.Toggled += delegate { Ctl.SetAutostart(autostart.On); };
            hidden.Toggled += delegate
            {
                Ctl.Config.StartHidden = hidden.On;
                Ctl.Save(false);
            };
            autoconnect.Toggled += delegate
            {
                Ctl.Config.AutoConnect = autoconnect.On;
                Ctl.Save(false);
            };
            service.Toggled += delegate { Ctl.SetService(service.On); };
            dns.Changed += delegate
            {
                Ctl.Config.Dns = dns.Value;
                Ctl.Save(true);
            };
            dnsAll.Toggled += delegate
            {
                Ctl.Config.DnsAll = dnsAll.On;
                Ctl.Save(true);
            };
            quic.Toggled += delegate
            {
                Ctl.Config.BlockQuic = quic.On;
                Ctl.Save(true);
            };
            voice.Toggled += delegate
            {
                Ctl.Config.VoiceGuard = voice.On;
                Ctl.Save(true);
            };
            everywhere.Toggled += delegate
            {
                Ctl.Config.Everywhere = everywhere.On;
                Ctl.Save(true);
            };
            log.Click += delegate
            {
                using (LogDialog d = new LogDialog(Ctl.Runtime.ServiceMode))
                {
                    d.ShowDialog(FindForm());
                }
            };
            folder.Click += delegate { Ctl.OpenDataFolder(); };
            Controls.Add(host);
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            host.SetBounds(0, 0, ClientSize.Width, ClientSize.Height);
            Stack(host, items, 0);
        }

        public override void Sync()
        {
            AppConfig cfg = Ctl.Config;
            bool idle = !Ctl.Busy;
            autostart.On = Ctl.AutostartOn;
            hidden.On = cfg.StartHidden;
            autoconnect.On = cfg.AutoConnect;
            service.On = Ctl.Runtime.ServiceMode;
            dns.Value = DohProvider.Find(cfg.Dns) != null ? DohProvider.Find(cfg.Dns).Id : "off";
            dnsAll.On = cfg.DnsAll;
            quic.On = cfg.BlockQuic;
            voice.On = cfg.VoiceGuard;
            everywhere.On = cfg.Everywhere;
            autostart.Enabled = idle;
            hidden.Enabled = idle;
            autoconnect.Enabled = idle;
            service.Enabled = idle;
            dns.Enabled = idle;
            dnsAll.Enabled = idle && cfg.DnsEnabled;
            quic.Enabled = idle;
            voice.Enabled = idle;
            everywhere.Enabled = idle;
        }
    }
}
