using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace EclipseConnection
{
    internal static class Startup
    {
        const string MutexName = "Global\\EclipseConnection.Setup";

        static string SavedLanguage()
        {
            try
            {
                if (!Paths.DataTrusted() || !File.Exists(Paths.Config)) return "auto";
                foreach (string line in File.ReadAllLines(Paths.Config, Encoding.UTF8))
                {
                    if (line.StartsWith("language=", StringComparison.OrdinalIgnoreCase)) return line.Substring(9);
                }
            }
            catch (Exception)
            {
            }
            return "auto";
        }

        static bool Quiet(string[] args)
        {
            foreach (string a in args)
            {
                string v = a.TrimStart('-', '/');
                if (v.Equals("quiet", StringComparison.OrdinalIgnoreCase) || v == "S") return true;
            }
            return false;
        }

        public static int Run(string[] args, Func<int> quietly, Func<StageForm> window)
        {
            SystemCalls.SystemLibrariesOnly();
            Environment.CurrentDirectory = Environment.SystemDirectory;
            Lang.Apply(SavedLanguage());
            bool quiet = Quiet(args);
            Theme.Init();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            bool created;
            using (Mutex mutex = new Mutex(true, MutexName, out created))
            {
                if (!created)
                {
                    if (!quiet) MessageBox.Show(Lang.T("busy"), Place.Product, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return 1;
                }
                if (quiet) return quietly();
                using (StageForm form = window())
                {
                    Application.Run(form);
                    return form.Code;
                }
            }
        }
    }

    internal sealed class Meter : Canvas
    {
        double goal;
        double shown;
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();

        public Meter()
        {
            Height = Theme.S(6);
            timer.Interval = 16;
            timer.Tick += delegate
            {
                shown += (goal - shown) * 0.14;
                if (Math.Abs(goal - shown) < 0.002)
                {
                    shown = goal;
                    timer.Stop();
                }
                Invalidate();
            };
        }

        public void Aim(double value)
        {
            goal = Math.Max(0, Math.Min(1, value));
            if (goal < shown) shown = goal;
            timer.Start();
        }

        public void Jump(double value)
        {
            goal = value;
            shown = value;
            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) timer.Dispose();
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Theme.Smooth(g);
            RectangleF r = new RectangleF(0, 0, Width, Height);
            Theme.FillRound(g, Theme.SurfaceActive, r, Height / 2f);
            if (shown > 0.001) Theme.FillRound(g, Theme.Accent, new RectangleF(0, 0, Math.Max(Height, (float)(Width * shown)), Height), Height / 2f);
        }
    }

    internal sealed class Emblem : Canvas
    {
        readonly Bitmap art;

        public Emblem(int size)
        {
            Size = new Size(size, size);
            art = IconArt.Render(size, true);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) art.Dispose();
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            e.Graphics.DrawImageUnscaled(art, 0, 0);
        }
    }

    internal abstract class StageForm : Form
    {
        protected readonly TextLabel Head;
        protected readonly TextLabel Sub;
        protected readonly TextLabel Body;
        protected readonly TextLabel ChoiceText;
        protected readonly ToggleSwitch Choice;
        protected readonly Meter Bar;
        protected readonly TextLabel State;
        protected readonly FlatButton Primary;
        protected readonly FlatButton Second;
        protected bool Working;
        public int Code = 1;
        Action onPrimary;
        Action onSecond;

        protected StageForm(string title)
        {
            Text = title;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Back;
            ForeColor = Theme.Text;
            Font = Theme.Font(9.5f, false);
            Icon = IconArt.AppIcon();
            ClientSize = new Size(Theme.S(420), Theme.S(440));
            int left = Theme.S(28);
            int width = ClientSize.Width - left * 2;
            Emblem emblem = new Emblem(Theme.S(84));
            emblem.Location = new Point((ClientSize.Width - emblem.Width) / 2, Theme.S(32));
            Controls.Add(emblem);
            Head = Line(Place.Product, Theme.Font(16f, true), Theme.Text, left, Theme.S(130), width, Theme.S(34));
            Sub = Line("", Theme.Font(9.5f, false), Theme.Muted, left, Theme.S(164), width, Theme.S(22));
            Body = Line("", Theme.Font(10f, false), Theme.Text, left, Theme.S(202), width, Theme.S(96));
            Body.Flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak;
            Choice = new ToggleSwitch();
            Choice.Location = new Point(ClientSize.Width - left - Choice.Width, Theme.S(318));
            Controls.Add(Choice);
            ChoiceText = Line("", Theme.Font(9.5f, false), Theme.Text, left, Choice.Top, Choice.Left - left - Theme.S(12), Choice.Height);
            ChoiceText.Flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
            State = Line("", Theme.Font(9f, false), Theme.Muted, left, Theme.S(306), width, Theme.S(20));
            Bar = new Meter();
            Bar.SetBounds(left, Theme.S(336), width, Bar.Height);
            Controls.Add(Bar);
            Primary = new FlatButton("", true);
            Second = new FlatButton("", false);
            Primary.Click += delegate { Press(onPrimary); };
            Second.Click += delegate { Press(onSecond); };
            Controls.Add(Primary);
            Controls.Add(Second);
            FormClosing += delegate(object sender, FormClosingEventArgs e)
            {
                if (Working && e.CloseReason == CloseReason.UserClosing) e.Cancel = true;
            };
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
            if (e.KeyCode == Keys.Enter) Press(onPrimary);
            else if (e.KeyCode == Keys.Escape && !Working) Close();
        }

        static void Press(Action action)
        {
            if (action != null) action();
        }

        TextLabel Line(string text, Font font, Color color, int x, int y, int w, int h)
        {
            TextLabel l = new TextLabel(text, font, color);
            l.Flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
            l.SetBounds(x, y, w, h);
            Controls.Add(l);
            return l;
        }

        protected void Buttons(string first, Action firstAction, string second, Action secondAction)
        {
            onPrimary = firstAction;
            onSecond = secondAction;
            Primary.Text = first ?? "";
            Second.Text = second ?? "";
            Primary.Visible = first != null;
            Second.Visible = second != null;
            int left = Theme.S(28);
            int gap = Theme.S(10);
            int room = ClientSize.Width - left * 2;
            int top = ClientSize.Height - Theme.S(28) - Primary.Height;
            int half = (room - gap) / 2;
            Second.SetBounds(left, top, half, Second.Height);
            Primary.SetBounds(second != null ? left + half + gap : left, top, second != null ? half : room, Primary.Height);
        }

        protected void Offer(string text, bool on)
        {
            ChoiceText.Text = text ?? "";
            ChoiceText.Visible = text != null;
            Choice.Visible = text != null;
            Choice.On = on;
        }

        protected void Meters(bool visible)
        {
            Bar.Visible = visible;
            State.Visible = visible;
        }

        protected void Show(double part, string text)
        {
            if (InvokeRequired)
            {
                BeginInvoke((MethodInvoker)delegate { Show(part, text); });
                return;
            }
            Bar.Aim(part);
            State.Set(text, Theme.Muted);
        }

        protected void Work(Action job, Action<Exception> finished)
        {
            Working = true;
            Offer(null, Choice.On);
            Meters(true);
            Buttons(null, null, null, null);
            Thread t = new Thread(delegate()
            {
                Exception failure = null;
                try
                {
                    job();
                }
                catch (Exception ex)
                {
                    failure = ex;
                }
                BeginInvoke((MethodInvoker)delegate
                {
                    Working = false;
                    finished(failure);
                });
            });
            t.SetApartmentState(ApartmentState.STA);
            t.IsBackground = false;
            t.Start();
        }
    }
}
