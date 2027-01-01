using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace EclipseConnection
{
    internal sealed class StrategyPage : PageBase
    {
        readonly TextLabel heading = new TextLabel(Lang.T("methods.title"), Theme.Font(13f, true), Theme.Text);
        readonly TextLabel info = new TextLabel("", Theme.Font(8.75f, false), Theme.Muted);
        readonly Panel list = ScrollHost();
        readonly List<StrategyRow> rows = new List<StrategyRow>();
        readonly FlatButton test = new FlatButton(Lang.T("methods.testall"), true);
        readonly FlatButton deep = new FlatButton(Lang.T("methods.deep"), false);
        readonly FlatButton custom = new FlatButton(Lang.T("methods.custom"), false);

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
                    Ctl.ChooseStrategy(id);
                };
                rows.Add(row);
                list.Controls.Add(row);
            }
            test.Click += delegate
            {
                if (Ctl.Testing) Ctl.CancelTest();
                else Ctl.AutoTest();
            };
            deep.Click += delegate
            {
                using (MessageDialog d = new MessageDialog(Lang.T("methods.deep"), Lang.F("scan.ask", Prober.Candidates().Count), Lang.T("rep.start"), true))
                {
                    if (d.ShowDialog(FindForm()) == DialogResult.OK) Ctl.DeepScan();
                }
            };
            custom.Click += delegate
            {
                using (CustomDialog d = new CustomDialog(Ctl.Config.Custom))
                {
                    if (d.ShowDialog(FindForm()) != DialogResult.OK) return;
                    Ctl.Config.Custom = d.Result;
                    Ctl.ChooseStrategy("custom");
                }
            };
            Controls.AddRange(new Control[] { heading, info, list, test, deep, custom });
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            int w = ClientSize.Width;
            heading.SetBounds(0, 0, w, Theme.S(30));
            info.SetBounds(0, Theme.S(32), w, Theme.S(36));
            int footer = test.Height + Theme.S(12);
            list.SetBounds(0, Theme.S(74), w, ClientSize.Height - Theme.S(74) - footer);
            int gap = Theme.S(8);
            int third = (w - gap * 2) / 3;
            int top = ClientSize.Height - test.Height;
            test.SetBounds(0, top, third, test.Height);
            deep.SetBounds(third + gap, top, third, deep.Height);
            custom.SetBounds((third + gap) * 2, top, w - (third + gap) * 2, custom.Height);
            Stack(list, rows.ConvertAll<Control>(delegate(StrategyRow r) { return r; }), 0);
        }

        public override void Sync()
        {
            AppConfig cfg = Ctl.Config;
            Isp isp = Isp.Find(cfg.Isp);
            string text = Lang.F("methods.info", isp.Name) + " ";
            text += cfg.Tested.Length > 0 ? Lang.F("methods.lasttest", cfg.Tested) : Lang.T("methods.hint");
            string net = Ctl.Status.Network.Length > 0 ? Ctl.Status.Network : Ctl.Network.Name;
            if (cfg.Profiles && net.Length > 0) text += " " + Lang.F("methods.network", net);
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
            test.Enabled = Ctl.Testing || !Ctl.Busy && !Ctl.Status.Healing;
            test.Text = Lang.T(Ctl.Testing ? "methods.stop" : "methods.testall");
            deep.Enabled = !Ctl.Busy && !Ctl.Status.Healing;
            if (Ctl.Testing) info.Set(Ctl.BusyText, Theme.Accent);
            custom.Enabled = !Ctl.Busy;
        }
    }

    internal sealed class AppsPage : PageBase
    {
        readonly TextLabel heading = new TextLabel(Lang.T("apps.title"), Theme.Font(13f, true), Theme.Text);
        readonly TextLabel info = new TextLabel(Lang.T("apps.info"), Theme.Font(8.75f, false), Theme.Muted);
        readonly Panel list = ScrollHost();
        readonly List<TargetRow> rows = new List<TargetRow>();
        readonly FlatButton add = new FlatButton(Lang.T("apps.add"), true);
        readonly FlatButton roblox = new FlatButton(Lang.T("apps.roblox"), false);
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
        readonly Selector language = new Selector("", true);
        readonly ToggleSwitch autostart = new ToggleSwitch();
        readonly ToggleSwitch hidden = new ToggleSwitch();
        readonly ToggleSwitch autoconnect = new ToggleSwitch();
        readonly ToggleSwitch service = new ToggleSwitch();
        readonly ToggleSwitch heal = new ToggleSwitch();
        readonly ToggleSwitch profiles = new ToggleSwitch();
        readonly FlatButton forget = new FlatButton(Lang.T("set.forgetbtn"), false);
        readonly Selector dns = new Selector("", true);
        readonly ToggleSwitch dnsAll = new ToggleSwitch();
        readonly ToggleSwitch near = new ToggleSwitch();
        readonly ToggleSwitch quic = new ToggleSwitch();
        readonly ToggleSwitch voice = new ToggleSwitch();
        readonly ToggleSwitch reset = new ToggleSwitch();
        readonly ToggleSwitch gentle = new ToggleSwitch();
        readonly ToggleSwitch everywhere = new ToggleSwitch();
        readonly ToggleSwitch lan = new ToggleSwitch();
        readonly FlatButton lanInfo = new FlatButton(Lang.T("set.show"), false);
        readonly ToggleSwitch monitor = new ToggleSwitch();
        readonly FlatButton monitorSet = new FlatButton(Lang.T("set.open"), false);
        readonly SettingRow monitorRow;
        readonly ToggleSwitch updateAuto = new ToggleSwitch();
        readonly FlatButton updateNow = new FlatButton(Lang.T("set.checkbtn"), false);
        readonly FlatButton report = new FlatButton(Lang.T("set.reportbtn"), false);
        readonly FlatButton log = new FlatButton(Lang.T("set.show"), false);
        readonly FlatButton folder = new FlatButton(Lang.T("set.open"), false);
        readonly SettingRow profilesRow;
        readonly SettingRow forgetRow;
        readonly SettingRow lanRow;
        readonly SettingRow updateRow;

        public SettingsPage(Controller ctl) : base(ctl)
        {
            language.Width = Theme.S(170);
            language.Add("auto", Lang.T("lang.auto"));
            language.Add("en", "English");
            language.Add("tr", "Türkçe");
            language.Add("es", "Español");
            dns.Width = Theme.S(170);
            foreach (DohProvider p in DohProvider.All) dns.Add(p.Id, p.Name);
            dns.Add("off", Lang.T("set.dnsoff"));
            foreach (FlatButton b in new FlatButton[] { forget, lanInfo, monitorSet, updateNow, report, log, folder }) b.Size = new Size(Theme.S(96), Theme.S(32));
            items.Add(new SectionLabel(Lang.T("sec.general")));
            items.Add(new SettingRow(Lang.T("set.language"), Lang.T("set.language.d"), language));
            items.Add(new SectionLabel(Lang.T("sec.startup")));
            items.Add(new SettingRow(Lang.T("set.autostart"), Lang.T("set.autostart.d"), autostart));
            items.Add(new SettingRow(Lang.T("set.hidden"), Lang.T("set.hidden.d"), hidden));
            items.Add(new SettingRow(Lang.T("set.autoconnect"), Lang.T("set.autoconnect.d"), autoconnect));
            items.Add(new SettingRow(Lang.T("set.service"), Lang.T("set.service.d"), service));
            items.Add(new SectionLabel(Lang.T("sec.protection")));
            items.Add(new SettingRow(Lang.T("set.heal"), Lang.T("set.heal.d"), heal));
            items.Add(new SettingRow(Lang.T("set.reset"), Lang.T("set.reset.d"), reset));
            profilesRow = new SettingRow(Lang.T("set.profiles"), Lang.T("set.profiles.d"), profiles);
            items.Add(profilesRow);
            forgetRow = new SettingRow(Lang.T("set.forget"), Lang.F("set.forget.d", 0), forget);
            items.Add(forgetRow);
            items.Add(new SectionLabel(Lang.T("sec.network")));
            items.Add(new SettingRow(Lang.T("set.dns"), Lang.T("set.dns.d"), dns));
            items.Add(new SettingRow(Lang.T("set.dnsall"), Lang.T("set.dnsall.d"), dnsAll));
            items.Add(new SettingRow(Lang.T("set.near"), Lang.T("set.near.d"), near));
            items.Add(new SettingRow(Lang.T("set.quic"), Lang.T("set.quic.d"), quic));
            items.Add(new SettingRow(Lang.T("set.voice"), Lang.T("set.voice.d"), voice));
            items.Add(new SettingRow(Lang.T("set.gentle"), Lang.T("set.gentle.d"), gentle));
            items.Add(new SettingRow(Lang.T("set.everywhere"), Lang.T("set.everywhere.d"), everywhere));
            lanRow = new SettingRow(Lang.T("set.lan"), Lang.T("set.lan.d"), lan);
            items.Add(lanRow);
            items.Add(new SettingRow(Lang.T("set.lansetup"), Lang.T("set.lansetup.d"), lanInfo));
            items.Add(new SectionLabel(Lang.T("sec.monitor")));
            items.Add(new SettingRow(Lang.T("set.monitor"), Lang.T("set.monitor.d"), monitor));
            monitorRow = new SettingRow(Lang.T("set.monitorset"), Lang.F("set.monitorset.d", 0, 0), monitorSet);
            items.Add(monitorRow);
            items.Add(new SectionLabel(Lang.T("sec.updates")));
            items.Add(new SettingRow(Lang.T("set.updateauto"), Lang.T("set.updateauto.d"), updateAuto));
            updateRow = new SettingRow(Lang.T("set.updatenow"), Lang.T("set.updatenow.d"), updateNow);
            items.Add(updateRow);
            items.Add(new SectionLabel(Lang.T("sec.maintenance")));
            items.Add(new SettingRow(Lang.T("set.report"), Lang.T("set.report.d"), report));
            items.Add(new SettingRow(Lang.T("set.log"), Lang.T("set.log.d"), log));
            items.Add(new SettingRow(Lang.T("set.folder"), Lang.T("set.folder.d"), folder));
            items.Add(new SettingRow("Eclipse Connection " + Program.Version, Lang.T("set.about"), null));
            foreach (Control c in items) host.Controls.Add(c);
            language.Changed += delegate
            {
                if (Lang.Normalize(language.Value) == Ctl.Config.Language) return;
                Ctl.SetLanguage(language.Value);
            };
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
            heal.Toggled += delegate
            {
                Ctl.Config.SelfHeal = heal.On;
                Ctl.Save(true);
            };
            reset.Toggled += delegate
            {
                Ctl.Config.ResetGuard = reset.On;
                Ctl.Save(true);
            };
            profiles.Toggled += delegate
            {
                Ctl.Config.Profiles = profiles.On;
                if (profiles.On) Ctl.Config.StrategyNet = "";
                Ctl.Save(true);
            };
            forget.Click += delegate
            {
                using (MessageDialog d = new MessageDialog(Lang.T("set.forget"), Lang.T("forget.ask"), Lang.T("set.forgetbtn"), true))
                {
                    if (d.ShowDialog(FindForm()) == DialogResult.OK) Ctl.ForgetNetworks();
                }
            };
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
            near.Toggled += delegate
            {
                Ctl.Config.NearMedia = near.On;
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
            gentle.Toggled += delegate
            {
                Ctl.Config.Gentle = gentle.On;
                Ctl.Save(true);
            };
            everywhere.Toggled += delegate
            {
                Ctl.Config.Everywhere = everywhere.On;
                Ctl.Save(true);
            };
            lan.Toggled += delegate
            {
                Ctl.Config.LanShare = lan.On;
                Ctl.Save(true);
                if (lan.On) ShowLan();
            };
            lanInfo.Click += delegate { ShowLan(); };
            monitor.Toggled += delegate { Ctl.SetMonitor(monitor.On); };
            monitorSet.Click += delegate { MonitorDialog.Edit(Ctl, FindForm()); };
            updateAuto.Toggled += delegate
            {
                Ctl.Config.UpdateCheck = updateAuto.On;
                Ctl.Save(false);
                if (updateAuto.On) Ctl.AutoUpdateTick();
            };
            updateNow.Click += delegate
            {
                if (Ctl.UpdateAvailable.Length > 0)
                {
                    Updater.OpenPage();
                    return;
                }
                using (MessageDialog d = new MessageDialog(Lang.T("set.updatenow"), Lang.F("upd.ask", Updater.Host), Lang.T("set.checkbtn"), true))
                {
                    if (d.ShowDialog(FindForm()) == DialogResult.OK) Ctl.CheckUpdates(true);
                }
            };
            report.Click += delegate
            {
                using (ReportDialog d = new ReportDialog(Ctl))
                {
                    d.ShowDialog(FindForm());
                }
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

        void ShowLan()
        {
            using (LanDialog d = new LanDialog(Ctl))
            {
                d.ShowDialog(FindForm());
            }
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
            StatusSnapshot st = Ctl.Status;
            bool idle = !Ctl.Busy;
            language.Value = cfg.Language;
            autostart.On = Ctl.AutostartOn;
            hidden.On = cfg.StartHidden;
            autoconnect.On = cfg.AutoConnect;
            service.On = Ctl.Runtime.ServiceMode;
            heal.On = cfg.SelfHeal;
            reset.On = cfg.ResetGuard;
            profiles.On = cfg.Profiles;
            dns.Value = DohProvider.Find(cfg.Dns) != null ? DohProvider.Find(cfg.Dns).Id : "off";
            dnsAll.On = cfg.DnsAll;
            near.On = cfg.NearMedia;
            quic.On = cfg.BlockQuic;
            voice.On = cfg.VoiceGuard;
            gentle.On = cfg.Gentle;
            everywhere.On = cfg.Everywhere;
            lan.On = cfg.LanShare;
            monitor.On = cfg.Monitor;
            monitorRow.Describe(Lang.F("set.monitorset.d", cfg.MonitorSeconds, cfg.HistoryDays), Theme.Muted);
            updateAuto.On = cfg.UpdateCheck;
            string net = st.Network.Length > 0 ? st.Network : Ctl.Network.Name;
            profilesRow.Describe(cfg.Profiles && net.Length > 0 ? Lang.F("set.profiles.now", net) : Lang.T("set.profiles.d"), Theme.Muted);
            forgetRow.Describe(Lang.F("set.forget.d", cfg.Networks.Count), Theme.Muted);
            if (!cfg.LanShare) lanRow.Describe(Lang.T("set.lan.d"), Theme.Muted);
            else if (Ctl.Network.IsPublic) lanRow.Describe(Lang.T("set.lan.public"), Theme.Bad);
            else if (!st.Running) lanRow.Describe(Lang.T("set.lan.idle"), Theme.Muted);
            else if (st.LanError.Length > 0 && !st.Lan) lanRow.Describe(st.LanError, Theme.Bad);
            else if (st.LanIp.Length > 0) lanRow.Describe(Lang.F("set.lan.on", st.LanIp), Theme.Good);
            else lanRow.Describe(Lang.T("set.lan.starting"), Theme.Muted);
            string available = Ctl.UpdateAvailable;
            if (Ctl.CheckingUpdate) updateRow.Describe(Lang.T("upd.checking"), Theme.Muted);
            else if (available.Length > 0) updateRow.Describe(Lang.F("upd.short", available), Theme.Accent);
            else if (Ctl.Update != null && !Ctl.Update.Ok) updateRow.Describe(Lang.F("upd.error", Ctl.Update.Error), Theme.Bad);
            else if (Ctl.Update != null) updateRow.Describe(Lang.F("upd.latest", Program.Version), Theme.Good);
            else updateRow.Describe(Lang.T("set.updatenow.d"), Theme.Muted);
            updateNow.Text = Lang.T(available.Length > 0 ? "set.downloadbtn" : "set.checkbtn");
            language.Enabled = idle;
            autostart.Enabled = idle;
            hidden.Enabled = idle;
            autoconnect.Enabled = idle;
            service.Enabled = idle;
            heal.Enabled = idle;
            reset.Enabled = idle;
            profiles.Enabled = idle;
            forget.Enabled = idle && cfg.Networks.Count > 0;
            dns.Enabled = idle;
            dnsAll.Enabled = idle && cfg.DnsEnabled;
            near.Enabled = idle && ((cfg.DnsEnabled && cfg.DnsAll) || cfg.LanShare);
            quic.Enabled = idle;
            voice.Enabled = idle;
            gentle.Enabled = idle;
            everywhere.Enabled = idle;
            lan.Enabled = idle;
            monitor.Enabled = idle;
            monitorSet.Enabled = idle;
            updateAuto.Enabled = idle;
            updateNow.Enabled = !Ctl.CheckingUpdate;
            report.Enabled = idle && !st.Healing;
        }
    }
}
