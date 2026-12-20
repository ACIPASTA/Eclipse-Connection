using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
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
            Cancel = new FlatButton("Vazgeç", false);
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

        protected T AddField<T>(T control, int width) where T : Control
        {
            control.SetBounds(Theme.S(20), Cursor0, width > 0 ? width : ClientSize.Width - Theme.S(40), control.Height);
            Controls.Add(control);
            Cursor0 += control.Height + Theme.S(12);
            return control;
        }

        protected void Fail(TextLabel status, string message)
        {
            status.Set(message, Theme.Bad);
        }
    }

    internal sealed class AppDialog : DarkDialog
    {
        readonly InputBox name = new InputBox();
        readonly InputBox exe = new InputBox();
        readonly InputBox domains = new InputBox();
        readonly TextLabel status;
        public TargetApp Result;

        public AppDialog() : base("Program ekle", 400, 330, "Ekle")
        {
            AddLabel("Görünen ad");
            AddField(name, 0);
            AddLabel("Program dosyası (örnek: Spotify.exe, virgülle birden fazla)");
            FlatButton browse = new FlatButton("Gözat…", false);
            browse.Size = new Size(Theme.S(84), exe.Height);
            int y = Cursor0;
            AddField(exe, ClientSize.Width - Theme.S(40) - browse.Width - Theme.S(8));
            browse.Location = new Point(exe.Right + Theme.S(8), y);
            Controls.Add(browse);
            AddLabel("Alan adları (isteğe bağlı, virgülle ayırın)");
            AddField(domains, 0);
            status = AddLabel("");
            browse.Click += delegate { Browse(); };
        }

        void Browse()
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Title = "Programı seçin";
                d.Filter = "Programlar (*.exe)|*.exe";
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
                    Fail(status, "Program adı .exe ile bitmeli: " + p);
                    return;
                }
                if (!processes.Contains(p)) processes.Add(p);
            }
            if (processes.Count == 0)
            {
                Fail(status, "En az bir program dosyası girin.");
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
                    Fail(status, "Geçersiz alan adı: " + raw.Trim());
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
        readonly Selector fake = new Selector("Sahte paket", false);
        readonly Selector ttl = new Selector("TTL", false);
        readonly Selector repeat = new Selector("Tekrar", false);
        readonly InputBox splits = new InputBox();
        readonly ToggleSwitch disorder = new ToggleSwitch();
        readonly TextLabel status;
        public CustomStrategy Result;

        public CustomDialog(CustomStrategy current) : base("Özel yöntem", 400, 470, "Kaydet")
        {
            fake.Add("0", "Yok");
            fake.Add(Fool.Ttl.ToString(), "Sabit TTL");
            fake.Add(Fool.AutoTtl.ToString(), "Otomatik TTL");
            fake.Add(Fool.BadSum.ToString(), "Bozuk sağlama");
            fake.Add(Fool.BadSeq.ToString(), "Geçmiş sıra numarası");
            fake.Add((Fool.BadSum | Fool.BadSeq).ToString(), "Bozuk sağlama + geçmiş sıra");
            fake.Add((Fool.AutoTtl | Fool.BadSum).ToString(), "Otomatik TTL + bozuk sağlama");
            for (int i = 1; i <= 20; i++) ttl.Add(i.ToString(), i.ToString());
            for (int i = 1; i <= 5; i++) repeat.Add(i.ToString(), i + " kez");
            AddLabel("Sahte ClientHello paketi ve kandırma biçimi");
            AddField(fake, 0);
            AddField(ttl, 0);
            AddField(repeat, 0);
            AddLabel("Bölme noktaları (sayı, sni = alan adı ortası, host = alan adı başı)");
            AddField(splits, 0);
            AddLabel("Parçaları ters sırada gönder");
            AddField(disorder, disorder.Width);
            status = AddLabel("");
            fake.Value = current.Fooling.ToString();
            if (fake.CurrentText.Length == 0) fake.Value = Fool.AutoTtl.ToString();
            ttl.Value = Math.Max(1, Math.Min(20, current.FakeTtl)).ToString();
            repeat.Value = Math.Max(1, Math.Min(5, current.Repeat)).ToString();
            splits.Text = current.Splits;
            disorder.On = current.Disorder;
        }

        protected override void Accept()
        {
            int[] parsed = Strategy.ParseSplits(splits.Text);
            int fooling = int.Parse(fake.Value);
            if (parsed.Length == 0 && fooling == 0)
            {
                Fail(status, "Sahte paket yoksa en az bir bölme noktası girin.");
                return;
            }
            CustomStrategy c = new CustomStrategy();
            c.Fooling = fooling;
            c.FakeTtl = int.Parse(ttl.Value);
            c.Repeat = int.Parse(repeat.Value);
            c.Splits = Strategy.FormatSplits(parsed);
            c.Disorder = disorder.On;
            Result = c;
            base.Accept();
        }
    }

    internal sealed class LogDialog : DarkDialog
    {
        readonly TextBox box = new TextBox();
        readonly string file;

        public LogDialog(bool serviceMode) : base("Günlük kayıtları", 560, 460, "Kapat")
        {
            file = Log.FileFor(serviceMode ? "service" : "panel");
            Cancel.Visible = false;
            FlatButton copy = new FlatButton("Kopyala", false);
            copy.Bounds = Cancel.Bounds;
            Controls.Add(copy);
            box.Multiline = true;
            box.ReadOnly = true;
            box.ScrollBars = ScrollBars.Vertical;
            box.BorderStyle = BorderStyle.None;
            box.BackColor = Theme.Surface;
            box.ForeColor = Theme.Text;
            box.Font = new Font("Consolas", 9f);
            box.WordWrap = false;
            box.SetBounds(Theme.S(16), Theme.S(16), ClientSize.Width - Theme.S(32), Ok.Top - Theme.S(30));
            Controls.Add(box);
            box.HandleCreated += delegate { Theme.DarkScroll(box); };
            copy.Click += delegate
            {
                try
                {
                    if (box.Text.Length > 0) Clipboard.SetText(box.Text);
                }
                catch (Exception)
                {
                }
            };
            Fill();
        }

        void Fill()
        {
            string text = Log.Tail(file, 400);
            box.Text = text.Length > 0 ? text : "Henüz kayıt yok.";
            box.SelectionStart = box.Text.Length;
            box.ScrollToCaret();
        }
    }
}
