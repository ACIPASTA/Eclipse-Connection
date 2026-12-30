using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace EclipseConnection
{
    internal static class SpeedText
    {
        public static string Mbps(double v)
        {
            return v <= 0 ? "—" : v.ToString(v < 100 ? "0.0" : "0", Lang.Culture);
        }

        public static string Date(string stored)
        {
            DateTime t;
            if (!DateTime.TryParseExact(stored, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out t)) return stored;
            return t.ToString("d MMM HH:mm", Lang.Culture);
        }
    }

    internal sealed class SpeedGauge : Canvas
    {
        const float Start = 150f;
        const float Sweep = 240f;
        double mbps;
        double fraction;
        string caption = "";
        string value = "—";
        Color color = Theme.Accent;

        public SpeedGauge()
        {
            Height = Theme.S(146);
        }

        public static double Position(double v)
        {
            return Math.Max(0, Math.Min(1, Math.Log10(1 + Math.Max(0, v)) / Math.Log10(1001)));
        }

        public void Show(double speed, double progress, string label, string text, Color tone)
        {
            mbps = speed;
            fraction = progress;
            caption = label;
            value = text;
            color = tone;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Theme.Smooth(g);
            float stroke = Theme.F(10);
            float r = (Height - stroke - Theme.F(4)) / 1.5f;
            float cx = Width / 2f;
            float cy = r + stroke / 2f + Theme.F(2);
            RectangleF box = new RectangleF(cx - r, cy - r, r * 2, r * 2);
            using (Pen track = new Pen(Theme.Border, stroke))
            {
                track.StartCap = LineCap.Round;
                track.EndCap = LineCap.Round;
                g.DrawArc(track, box, Start, Sweep);
            }
            float sweep = (float)(Sweep * Position(mbps));
            if (sweep > 0.5f)
            {
                using (Pen pen = new Pen(color, stroke))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    g.DrawArc(pen, box, Start, sweep);
                }
            }
            TextFormatFlags center = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
            int left = (int)(cx - r + stroke);
            int width = (int)(r * 2 - stroke * 2);
            Theme.DrawText(g, value, Theme.Font(26f, true), new Rectangle(left, (int)(cy - Theme.F(36)), width, Theme.S(48)), Theme.Text, center);
            Theme.DrawText(g, "Mbps", Theme.Font(9f, false), new Rectangle(left, (int)(cy + Theme.F(10)), width, Theme.S(18)), Theme.Muted, center);
            Theme.DrawText(g, caption, Theme.Font(8.75f, true), new Rectangle(0, (int)(cy + Theme.F(30)), Width, Theme.S(18)), color, center);
            if (fraction > 0)
            {
                float w = Theme.F(90);
                float y = cy + Theme.F(52);
                using (Pen back = new Pen(Theme.Border, Theme.F(2)))
                using (Pen fore = new Pen(color, Theme.F(2)))
                {
                    g.DrawLine(back, cx - w / 2, y, cx + w / 2, y);
                    g.DrawLine(fore, cx - w / 2, y, cx - w / 2 + (float)(w * Math.Min(1, fraction)), y);
                }
            }
        }
    }

    internal sealed class SpeedMetrics : Canvas
    {
        readonly string[] captions = { Lang.T("speed.down"), Lang.T("speed.up"), Lang.T("speed.ping"), Lang.T("speed.jitter") };
        string[] values = { "—", "—", "—", "—" };

        public SpeedMetrics()
        {
            Height = Theme.S(54);
        }

        public void Show(SpeedState s)
        {
            values = new string[]
            {
                SpeedText.Mbps(s.Down), SpeedText.Mbps(s.Up),
                s.Ping >= 0 ? s.Ping + " ms" : "—", s.Jitter >= 0 ? s.Jitter + " ms" : "—"
            };
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Theme.Smooth(g);
            Theme.FillRound(g, Theme.Surface, new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), Theme.F(10));
            TextFormatFlags flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
            for (int i = 0; i < captions.Length; i++)
            {
                int x = Width * i / captions.Length;
                int w = Width * (i + 1) / captions.Length - x;
                Theme.DrawText(g, captions[i], Theme.Font(8f, false), new Rectangle(x, Theme.S(7), w, Theme.S(17)), Theme.Muted, flags);
                Theme.DrawText(g, values[i], Theme.Font(11f, true), new Rectangle(x, Theme.S(24), w, Theme.S(22)), Theme.Text, flags);
            }
        }
    }

    internal sealed class SpeedRow : Canvas
    {
        readonly SpeedRecord record;

        public SpeedRow(SpeedRecord record)
        {
            this.record = record;
            Height = Theme.S(32);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Theme.Smooth(g);
            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
            float dot = Theme.F(7);
            using (SolidBrush b = new SolidBrush(record.Protected ? Theme.Good : Theme.Faint))
            {
                g.FillEllipse(b, Theme.F(4), (Height - dot) / 2f, dot, dot);
            }
            int x = Theme.S(18);
            Font small = Theme.Font(8.5f, false);
            string values = "↓ " + SpeedText.Mbps(record.Down) + "   ↑ " + SpeedText.Mbps(record.Up) + "   " + record.Ping + " ms";
            Font bold = Theme.Font(8.75f, true);
            int right = Theme.TextWidth(values, bold);
            Theme.DrawText(g, SpeedText.Date(record.Time) + " · " + Lang.T(record.Protected ? "speed.on" : "speed.off"), small, new Rectangle(x, 0, Width - right - x - Theme.S(12), Height), Theme.Muted, flags | TextFormatFlags.Left);
            Theme.DrawText(g, values, bold, new Rectangle(Width - right - Theme.S(4), 0, right, Height), Theme.Text, flags | TextFormatFlags.Right);
            using (Pen p = new Pen(Theme.Border))
            {
                g.DrawLine(p, Theme.S(4), Height - 1, Width - Theme.S(4), Height - 1);
            }
        }
    }

    internal sealed class SpeedPage : PageBase
    {
        readonly TextLabel heading = new TextLabel(Lang.T("speed.title"), Theme.Font(13f, true), Theme.Text);
        readonly TextLabel info = new TextLabel(Lang.F("speed.info", SpeedTest.Host), Theme.Font(8.75f, false), Theme.Muted);
        readonly SpeedGauge gauge = new SpeedGauge();
        readonly SpeedMetrics metrics = new SpeedMetrics();
        readonly TextLabel note = new TextLabel("", Theme.Font(8.75f, false), Theme.Muted);
        readonly FlatButton start = new FlatButton(Lang.T("speed.start"), true);
        readonly FlatButton compare = new FlatButton(Lang.T("speed.compare"), false);
        readonly TextLabel historyTitle = new TextLabel(Lang.T("speed.history"), Theme.Font(8.5f, true), Theme.Faint);
        readonly TextLabel clear = new TextLabel(Lang.T("speed.clear"), Theme.Font(8.5f, false), Theme.Muted);
        readonly Panel list = ScrollHost();
        readonly List<Control> rows = new List<Control>();
        readonly EventHandler speedChanged;
        string builtFor;

        public SpeedPage(Controller ctl) : base(ctl)
        {
            info.Flags = TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis;
            note.Flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis;
            clear.Flags = TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
            clear.Cursor = Cursors.Hand;
            start.Click += delegate
            {
                if (Ctl.SpeedRunning) Ctl.CancelSpeed();
                else Ctl.StartSpeed(false);
            };
            compare.Click += delegate { Ctl.StartSpeed(true); };
            clear.Click += delegate
            {
                if (!Ctl.SpeedRunning) Ctl.ClearSpeeds();
            };
            speedChanged = delegate { ShowState(); };
            ctl.SpeedChanged += speedChanged;
            Controls.AddRange(new Control[] { heading, info, gauge, metrics, note, start, compare, historyTitle, clear, list });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) Ctl.SpeedChanged -= speedChanged;
            base.Dispose(disposing);
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            int w = ClientSize.Width;
            heading.SetBounds(0, 0, w, Theme.S(30));
            info.SetBounds(0, Theme.S(32), w, Theme.S(36));
            int y = Theme.S(74);
            gauge.SetBounds(0, y, w, gauge.Height);
            y += gauge.Height + Theme.S(4);
            metrics.SetBounds(0, y, w, metrics.Height);
            y += metrics.Height + Theme.S(4);
            note.SetBounds(0, y, w, Theme.S(34));
            y += Theme.S(38);
            int half = (w - Theme.S(10)) / 2;
            start.SetBounds(0, y, half, start.Height);
            compare.SetBounds(half + Theme.S(10), y, w - half - Theme.S(10), compare.Height);
            y += start.Height + Theme.S(10);
            historyTitle.SetBounds(Theme.S(4), y, w / 2, Theme.S(20));
            clear.SetBounds(w - Theme.S(104), y, Theme.S(100), Theme.S(20));
            y += Theme.S(22);
            list.SetBounds(0, y, w, Math.Max(Theme.S(32), ClientSize.Height - y));
            Stack(list, rows, 0);
        }

        void ShowState()
        {
            SpeedState s = Ctl.Speed;
            if (!Ctl.SpeedRunning)
            {
                SpeedState idle = s;
                if (idle.Down <= 0 && Ctl.Config.Speeds.Count > 0)
                {
                    SpeedRecord r = Ctl.Config.Speeds[0];
                    idle = new SpeedState();
                    idle.Down = r.Down;
                    idle.Up = r.Up;
                    idle.Ping = r.Ping;
                    idle.Jitter = r.Jitter;
                }
                gauge.Show(idle.Down, 0, idle.Down > 0 ? Lang.T("speed.down") : Lang.T("speed.ready"), SpeedText.Mbps(idle.Down), Theme.Accent);
                metrics.Show(idle);
                return;
            }
            string label = Lang.T(s.Stage == SpeedStage.Upload ? "speed.stage.up" : s.Stage == SpeedStage.Download ? "speed.stage.down" : "speed.stage.ping");
            if (s.Server.Length > 0) label += " · Cloudflare " + s.Server;
            gauge.Show(s.Mbps, s.Fraction, label, SpeedText.Mbps(s.Mbps), s.Stage == SpeedStage.Upload ? Theme.Good : Theme.Accent);
            metrics.Show(s);
        }

        void Rebuild()
        {
            List<string> keys = new List<string>();
            foreach (SpeedRecord r in Ctl.Config.Speeds) keys.Add(r.Pack());
            string key = string.Join("|", keys.ToArray());
            if (key == builtFor) return;
            builtFor = key;
            list.SuspendLayout();
            foreach (Control c in rows) c.Dispose();
            rows.Clear();
            list.Controls.Clear();
            foreach (SpeedRecord r in Ctl.Config.Speeds) rows.Add(new SpeedRow(r));
            if (rows.Count == 0)
            {
                TextLabel empty = new TextLabel(Lang.T("speed.empty"), Theme.Font(8.75f, false), Theme.Faint);
                empty.Height = Theme.S(30);
                rows.Add(empty);
            }
            foreach (Control c in rows) list.Controls.Add(c);
            list.ResumeLayout();
            PerformLayout();
        }

        public override void Sync()
        {
            Rebuild();
            ShowState();
            note.Set(Ctl.SpeedNote, Ctl.SpeedNoteIsError ? Theme.Bad : Theme.Text);
            start.Text = Lang.T(Ctl.SpeedRunning ? "speed.stop" : "speed.start");
            start.Enabled = Ctl.SpeedRunning || !Ctl.Busy;
            compare.Enabled = !Ctl.SpeedRunning && !Ctl.Busy && !Ctl.Status.Healing;
            clear.Visible = Ctl.Config.Speeds.Count > 0 && !Ctl.SpeedRunning;
        }
    }
}
