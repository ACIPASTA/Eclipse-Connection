using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace EclipseConnection
{
    internal class DarkDialog : Form
    {
        protected readonly FlatButton Ok;
        protected readonly FlatButton Cancel;
        protected int Cursor0;

        public DarkDialog(string title, int width, int height, string okText)
        {
            Text = title;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Back;
            ForeColor = Theme.Text;
            Font = Theme.Font(9.5f, false);
            ClientSize = new Size(Theme.S(width), Theme.S(height));
            Icon = IconArt.AppIcon();
            Ok = new FlatButton(okText, true);
            Cancel = new FlatButton(Lang.T("dlg.cancel"), false);
            Ok.Width = Theme.S(110);
            Cancel.Width = Theme.S(110);
            Ok.Location = new Point(ClientSize.Width - Theme.S(20) - Ok.Width, ClientSize.Height - Theme.S(18) - Ok.Height);
            Cancel.Location = new Point(Ok.Left - Theme.S(10) - Cancel.Width, Ok.Top);
            Ok.Click += delegate { Accept(); };
            Cancel.Click += delegate
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };
            Controls.Add(Ok);
            Controls.Add(Cancel);
            Cursor0 = Theme.S(18);
            KeyPreview = true;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Win32.DarkFrame(Handle, Theme.Back);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
            }
        }

        protected virtual void Accept()
        {
            DialogResult = DialogResult.OK;
            Close();
        }

        protected TextLabel AddLabel(string text)
        {
            TextLabel l = new TextLabel(text, Theme.Font(8.75f, false), Theme.Muted);
            l.SetBounds(Theme.S(20), Cursor0, ClientSize.Width - Theme.S(40), Theme.S(20));
            Controls.Add(l);
            Cursor0 += Theme.S(22);
            return l;
        }

        protected TextLabel AddParagraph(string text, Font font, Color color)
        {
            int width = ClientSize.Width - Theme.S(40);
            Size need = TextRenderer.MeasureText(text, font, new Size(width, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
            TextLabel l = new TextLabel(text, font, color);
            l.Flags = TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding;
            l.SetBounds(Theme.S(20), Cursor0, width, need.Height + Theme.S(4));
            Controls.Add(l);
            Cursor0 += l.Height + Theme.S(10);
            return l;
        }

        protected T AddField<T>(T control, int width) where T : Control
        {
            control.SetBounds(Theme.S(20), Cursor0, width > 0 ? width : ClientSize.Width - Theme.S(40), control.Height);
            Controls.Add(control);
            Cursor0 += control.Height + Theme.S(12);
            return control;
        }

        protected void AddToggle(string text, ToggleSwitch toggle)
        {
            toggle.Location = new Point(ClientSize.Width - Theme.S(20) - toggle.Width, Cursor0);
            TextLabel l = new TextLabel(text, Theme.Font(9.25f, false), Theme.Text);
            l.SetBounds(Theme.S(20), Cursor0, toggle.Left - Theme.S(28), toggle.Height);
            Controls.Add(l);
            Controls.Add(toggle);
            Cursor0 += toggle.Height + Theme.S(8);
        }

        protected void FitHeight()
        {
            int height = Cursor0 + Theme.S(8) + Ok.Height + Theme.S(18);
            ClientSize = new Size(ClientSize.Width, height);
            Ok.Top = ClientSize.Height - Theme.S(18) - Ok.Height;
            Cancel.Top = Ok.Top;
        }

        protected TextBox AddViewer(int top, int bottom)
        {
            TextBox box = new TextBox();
            box.Multiline = true;
            box.ReadOnly = true;
            box.ScrollBars = ScrollBars.Vertical;
            box.BorderStyle = BorderStyle.None;
            box.BackColor = Theme.Surface;
            box.ForeColor = Theme.Text;
            box.Font = new Font("Consolas", 9f);
            box.WordWrap = false;
            box.SetBounds(Theme.S(16), top, ClientSize.Width - Theme.S(32), bottom - top);
            Controls.Add(box);
            box.HandleCreated += delegate { Theme.DarkScroll(box); };
            return box;
        }

        protected static void Copy(string text)
        {
            try
            {
                if (!string.IsNullOrEmpty(text)) Clipboard.SetText(text);
            }
            catch (Exception)
            {
            }
        }

        protected void Fail(TextLabel status, string message)
        {
            status.Set(message, Theme.Bad);
        }
    }

    internal sealed class MessageDialog : DarkDialog
    {
        public MessageDialog(string title, string message, string okText, bool cancel) : base(title, 420, 200, okText)
        {
            AddParagraph(message, Theme.Font(9.5f, false), Theme.Text);
            Cancel.Visible = cancel;
            FitHeight();
        }
    }

    internal sealed class AppDialog : DarkDialog
    {
        readonly InputBox name = new InputBox();
        readonly InputBox exe = new InputBox();
        readonly InputBox domains = new InputBox();
        readonly TextLabel status;
        public TargetApp Result;

        public AppDialog() : base(Lang.T("app.title"), 400, 330, Lang.T("app.add"))
        {
            AddLabel(Lang.T("app.name"));
            AddField(name, 0);
            AddLabel(Lang.T("app.exe"));
            FlatButton browse = new FlatButton(Lang.T("app.browse"), false);
            browse.Size = new Size(Theme.S(84), exe.Height);
            int y = Cursor0;
            AddField(exe, ClientSize.Width - Theme.S(40) - browse.Width - Theme.S(8));
            browse.Location = new Point(exe.Right + Theme.S(8), y);
            Controls.Add(browse);
            AddLabel(Lang.T("app.domains"));
            AddField(domains, 0);
            status = AddLabel("");
            browse.Click += delegate { Browse(); };
        }

        void Browse()
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Title = Lang.T("app.pick");
                d.Filter = Lang.T("app.filter") + " (*.exe)|*.exe";
                d.CheckFileExists = true;
                if (d.ShowDialog(this) != DialogResult.OK) return;
                exe.Text = Path.GetFileName(d.FileName);
                if (name.Text.Trim().Length == 0)
                {
                    string product = "";
                    try
                    {
                        product = FileVersionInfo.GetVersionInfo(d.FileName).ProductName ?? "";
                    }
                    catch (Exception)
                    {
                    }
                    name.Text = product.Trim().Length > 0 ? product.Trim() : Path.GetFileNameWithoutExtension(d.FileName);
                }
            }
        }

        protected override void Accept()
        {
            List<string> processes = new List<string>();
            foreach (string raw in exe.Text.Split(new char[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string p = raw.Trim().Trim('"');
                if (p.Length == 0) continue;
                if (!p.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || p.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
                {
                    Fail(status, Lang.F("app.badexe", p));
                    return;
                }
                if (!processes.Contains(p)) processes.Add(p);
            }
            if (processes.Count == 0)
            {
                Fail(status, Lang.T("app.noexe"));
                return;
            }
            List<string> hosts = new List<string>();
            foreach (string raw in domains.Text.Split(new char[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string h = raw.Trim().Trim('.').ToLowerInvariant();
                if (h.StartsWith("*.", StringComparison.Ordinal)) h = h.Substring(2);
                if (h.Length == 0) continue;
                if (h.IndexOf('.') < 0 || h.IndexOf('/') >= 0 || h.IndexOf(':') >= 0)
                {
                    Fail(status, Lang.F("app.baddomain", raw.Trim()));
                    return;
                }
                if (!hosts.Contains(h)) hosts.Add(h);
            }
            TargetApp app = new TargetApp();
            app.Name = name.Text.Trim().Length > 0 ? name.Text.Trim() : Path.GetFileNameWithoutExtension(processes[0]);
            app.Processes = processes;
            app.Domains = hosts;
            Result = app;
            base.Accept();
        }
    }

    internal sealed class CustomDialog : DarkDialog
    {
        readonly Selector fake = new Selector(Lang.T("cus.fake"), false);
        readonly Selector ttl = new Selector("TTL", false);
        readonly Selector repeat = new Selector(Lang.T("cus.repeat"), false);
        readonly InputBox splits = new InputBox();
        readonly ToggleSwitch disorder = new ToggleSwitch();
        readonly ToggleSwitch mirror = new ToggleSwitch();
        readonly ToggleSwitch wrap = new ToggleSwitch();
        readonly ToggleSwitch mask = new ToggleSwitch();
        readonly ToggleSwitch overlap = new ToggleSwitch();
        readonly TextLabel status;
        public CustomStrategy Result;

        public CustomDialog(CustomStrategy current) : base(Lang.T("cus.title"), 400, 470, Lang.T("dlg.save"))
        {
            fake.Add("0", Lang.T("cus.none"));
            fake.Add(Fool.Ttl.ToString(), Lang.T("cus.ttl"));
            fake.Add(Fool.AutoTtl.ToString(), Lang.T("cus.autottl"));
            fake.Add(Fool.BadSum.ToString(), Lang.T("cus.badsum"));
            fake.Add(Fool.BadSeq.ToString(), Lang.T("cus.badseq"));
            fake.Add((Fool.BadSum | Fool.BadSeq).ToString(), Lang.T("cus.sumseq"));
            fake.Add((Fool.AutoTtl | Fool.BadSum).ToString(), Lang.T("cus.ttlsum"));
            fake.Add(Fool.Md5.ToString(), Lang.T("cus.md5"));
            fake.Add(Fool.NoAck.ToString(), Lang.T("cus.noack"));
            fake.Add((Fool.Md5 | Fool.NoAck).ToString(), Lang.T("cus.md5noack"));
            for (int i = 1; i <= 20; i++) ttl.Add(i.ToString(), i.ToString());
            for (int i = 1; i <= 5; i++) repeat.Add(i.ToString(), Lang.F("cus.times", i));
            AddLabel(Lang.T("cus.fakelabel"));
            AddField(fake, 0);
            AddField(ttl, 0);
            AddField(repeat, 0);
            AddLabel(Lang.T("cus.splits"));
            AddField(splits, 0);
            AddToggle(Lang.T("cus.disorder"), disorder);
            AddToggle(Lang.T("cus.mirror"), mirror);
            AddToggle(Lang.T("cus.wrap"), wrap);
            AddToggle(Lang.T("cus.mask"), mask);
            AddToggle(Lang.T("cus.overlap"), overlap);
            status = AddLabel("");
            FitHeight();
            disorder.Toggled += delegate
            {
                if (disorder.On) overlap.On = false;
            };
            overlap.Toggled += delegate
            {
                if (!overlap.On) return;
                disorder.On = false;
                mask.On = false;
            };
            wrap.Toggled += delegate
            {
                if (wrap.On) mask.On = false;
            };
            mask.Toggled += delegate
            {
                if (!mask.On) return;
                wrap.On = false;
                overlap.On = false;
            };
            fake.Value = current.Fooling.ToString();
            if (fake.CurrentText.Length == 0) fake.Value = Fool.AutoTtl.ToString();
            ttl.Value = Math.Max(1, Math.Min(20, current.FakeTtl)).ToString();
            repeat.Value = Math.Max(1, Math.Min(5, current.Repeat)).ToString();
            splits.Text = current.Splits;
            disorder.On = current.Disorder && !current.Overlap;
            mirror.On = current.Mirror;
            wrap.On = current.Wrap;
            mask.On = current.Mask && !current.Wrap && !current.Overlap;
            overlap.On = current.Overlap;
        }

        protected override void Accept()
        {
            int[] parsed = Strategy.ParseSplits(splits.Text);
            int fooling = int.Parse(fake.Value);
            if (parsed.Length == 0 && fooling == 0 && !overlap.On)
            {
                Fail(status, Lang.T("cus.needsplit"));
                return;
            }
            CustomStrategy c = new CustomStrategy();
            c.Fooling = fooling;
            c.FakeTtl = int.Parse(ttl.Value);
            c.Repeat = int.Parse(repeat.Value);
            c.Splits = Strategy.FormatSplits(parsed);
            c.Disorder = disorder.On;
            c.Mirror = mirror.On;
            c.Wrap = wrap.On;
            c.Mask = mask.On;
            c.Overlap = overlap.On;
            Result = c;
            base.Accept();
        }
    }

    internal sealed class LogDialog : DarkDialog
    {
        readonly TextBox box;
        readonly string file;

        public LogDialog(bool serviceMode) : base(Lang.T("log.title"), 560, 460, Lang.T("dlg.close"))
        {
            file = Log.FileFor(serviceMode ? "service" : "panel");
            Cancel.Visible = false;
            FlatButton copy = new FlatButton(Lang.T("dlg.copy"), false);
            copy.Bounds = Cancel.Bounds;
            Controls.Add(copy);
            box = AddViewer(Theme.S(16), Ok.Top - Theme.S(14));
            copy.Click += delegate { Copy(box.Text); };
            string text = Log.Tail(file, 400);
            box.Text = text.Length > 0 ? text : Lang.T("log.empty");
            box.SelectionStart = box.Text.Length;
            box.ScrollToCaret();
        }
    }

    internal sealed class ReportDialog : DarkDialog
    {
        readonly Controller ctl;
        readonly TextBox box;
        readonly FlatButton save = new FlatButton(Lang.T("dlg.saveas"), false);
        readonly TextLabel status;
        int state;
        string report = "";

        public ReportDialog(Controller ctl) : base(Lang.T("rep.dialog"), 620, 520, Lang.T("rep.start"))
        {
            this.ctl = ctl;
            Cancel.Text = Lang.T("dlg.close");
            save.Width = Theme.S(110);
            save.Location = new Point(Theme.S(20), Ok.Top);
            save.Visible = false;
            Controls.Add(save);
            status = new TextLabel("", Theme.Font(8.75f, false), Theme.Muted);
            status.SetBounds(Theme.S(16), Ok.Top - Theme.S(34), ClientSize.Width - Theme.S(32), Theme.S(22));
            Controls.Add(status);
            box = AddViewer(Theme.S(16), status.Top - Theme.S(6));
            box.WordWrap = true;
            box.Text = Lang.T("rep.intro").Replace("\n", "\r\n");
            save.Click += delegate { SaveReport(); };
            Shown += delegate
            {
                box.SelectionStart = 0;
                box.SelectionLength = 0;
            };
            FormClosing += delegate
            {
                if (state == 1) ctl.CancelReport();
            };
        }

        protected override void Accept()
        {
            if (state == 0) Begin();
            else if (state == 2) Copy(report);
        }

        void Begin()
        {
            bool started = ctl.StartReport(delegate(string message)
            {
                if (!IsDisposed) status.Set(message, Theme.Muted);
            }, Finished);
            if (!started)
            {
                status.Set(ctl.Notice.Length > 0 ? ctl.Notice : Lang.T("rep.busy"), Theme.Bad);
                return;
            }
            state = 1;
            Ok.Enabled = false;
            Ok.Text = Lang.T("rep.running");
            box.Text = Lang.T("rep.p.start");
            status.Set(Lang.T("rep.p.start"), Theme.Muted);
        }

        void Finished(string text, string error)
        {
            if (IsDisposed) return;
            state = 2;
            if (text == null)
            {
                state = 0;
                Ok.Enabled = true;
                Ok.Text = Lang.T("rep.start");
                status.Set(error ?? Lang.T("rep.cancelled"), Theme.Bad);
                return;
            }
            report = text;
            box.Text = text;
            box.SelectionStart = 0;
            box.ScrollToCaret();
            Ok.Enabled = true;
            Ok.Text = Lang.T("dlg.copy");
            save.Visible = true;
            status.Set(error != null ? error : Lang.T("rep.ready"), error != null ? Theme.Bad : Theme.Good);
        }

        void SaveReport()
        {
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Title = Lang.T("dlg.saveas");
                d.Filter = Lang.T("rep.filter") + " (*.txt)|*.txt";
                d.FileName = "EclipseConnection-report-" + DateTime.Now.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture) + ".txt";
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    File.WriteAllText(d.FileName, report, new UTF8Encoding(true));
                    status.Set(Lang.T("rep.filesaved"), Theme.Good);
                }
                catch (Exception ex)
                {
                    status.Set(ex.Message, Theme.Bad);
                }
            }
        }
    }

    internal sealed class LanDialog : DarkDialog
    {
        public LanDialog(Controller ctl) : base(Lang.T("lan.title"), 520, 300, Lang.T("dlg.close"))
        {
            Cancel.Visible = false;
            AppConfig cfg = ctl.Config;
            StatusSnapshot st = ctl.Status;
            string state;
            Color color = Theme.Muted;
            string ip = st.Running && st.Lan ? st.LanIp : "";
            if (!cfg.LanShare) state = Lang.T("lan.off");
            else if (!st.Running) state = Lang.T("lan.idle");
            else if (ip.Length > 0)
            {
                state = Lang.F("lan.ready", ip);
                color = Theme.Good;
            }
            else if (st.LanError.Length > 0)
            {
                state = st.LanError;
                color = Theme.Bad;
            }
            else state = Lang.T("lan.starting");
            AddParagraph(state, Theme.Font(10f, true), color);
            if (ctl.Network.IsPublic)
            {
                AddParagraph(Lang.T("lan.public"), Theme.Font(9f, false), Theme.Bad);
            }
            string pc = ip.Length > 0 ? ip : Lang.T("lan.pcip");
            AddParagraph(Lang.F("lan.steps", pc), Theme.Font(9f, false), Theme.Text);
            AddParagraph(Lang.T("lan.notes"), Theme.Font(8.5f, false), Theme.Muted);
            if (ip.Length > 0)
            {
                FlatButton copy = new FlatButton(Lang.T("lan.copyip"), false);
                copy.Width = Theme.S(130);
                copy.Location = new Point(Theme.S(20), Ok.Top);
                copy.Click += delegate { Copy(ip); };
                Controls.Add(copy);
            }
            FitHeight();
            foreach (Control c in Controls)
            {
                FlatButton b = c as FlatButton;
                if (b != null && b != Ok && b != Cancel) b.Top = Ok.Top;
            }
        }
    }
}
