using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace EclipseConnection
{
    internal class PageBase : Panel
    {
        protected readonly Controller Ctl;

        public PageBase(Controller ctl)
        {
            Ctl = ctl;
            BackColor = Theme.Back;
            ForeColor = Theme.Text;
            Dock = DockStyle.Fill;
            DoubleBuffered = true;
        }

        public virtual void Sync()
        {
        }

        protected static Panel ScrollHost()
        {
            Panel p = new Panel();
            p.AutoScroll = true;
            p.BackColor = Theme.Back;
            p.HandleCreated += delegate(object s, EventArgs e) { Theme.DarkScroll((Control)s); };
            return p;
        }

        protected static void Stack(Panel host, IList<Control> rows, int gap)
        {
            int total = 0;
            foreach (Control c in rows) total += c.Height + gap;
            bool scroll = total > host.Height;
            int width = host.Width - (scroll ? SystemInformation.VerticalScrollBarWidth + Theme.S(4) : 0);
            int y = host.AutoScrollPosition.Y;
            host.SuspendLayout();
            foreach (Control c in rows)
            {
                c.SetBounds(0, y, Math.Max(10, width), c.Height);
                y += c.Height + gap;
            }
            host.ResumeLayout();
        }
    }

    internal sealed class InfoCard : Canvas
    {
        public string Caption = "";
        public string Value = "";
        public string Badge = "";
        public Color BadgeFore = Theme.Accent;
        public Color BadgeBack = Theme.AccentSoft;

        public InfoCard()
        {
            Height = Theme.S(60);
            Cursor = Cursors.Hand;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Theme.Smooth(g);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Theme.FillRound(g, Hover ? Theme.SurfaceHover : Theme.Surface, r, Theme.F(10));
            Theme.DrawRound(g, Theme.Border, r, Theme.F(10), 1f);
            int pad = Theme.S(14);
            int chevron = Theme.S(7);
            int right = Width - pad - chevron - Theme.S(10);
            int badgeWidth = 0;
            Font badgeFont = Theme.Font(7f, true);
            if (Badge.Length > 0)
            {
                badgeWidth = Theme.TextWidth(Badge, badgeFont) + Theme.S(12);
                int h = Theme.S(18);
                RectangleF pill = new RectangleF(right - badgeWidth, (Height - h) / 2f, badgeWidth, h);
                Theme.FillRound(g, BadgeBack, pill, h / 2f);
                Theme.DrawText(g, Badge, badgeFont, Rectangle.Round(pill), BadgeFore, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
                badgeWidth += Theme.S(10);
            }
            Theme.DrawText(g, Caption, Theme.Font(8.5f, false), new Rectangle(pad, Theme.S(10), right - pad - badgeWidth, Theme.S(18)), Theme.Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            Theme.DrawText(g, Value, Theme.Font(10.5f, true), new Rectangle(pad, Theme.S(28), right - pad - badgeWidth, Theme.S(22)), Theme.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            float cx = Width - pad - chevron / 2f;
            float cy = Height / 2f;
            using (Pen p = new Pen(Theme.Muted, Theme.F(1.6f)))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                g.DrawLines(p, new PointF[] { new PointF(cx - chevron / 4f, cy - chevron / 2f), new PointF(cx + chevron / 4f, cy), new PointF(cx - chevron / 4f, cy + chevron / 2f) });
            }
        }
    }

    internal sealed class LatencyStrip : Canvas
    {
        int[] samples = new int[0];
        LatencyStats stats = new LatencyStats();

        public LatencyStrip()
        {
            Height = Theme.S(40);
        }

        public void Show(int[] values)
        {
            samples = values;
            stats = LatencyStats.From(values);
            Invalidate();
        }

        static Color Grade(int ms)
        {
            return ms < 0 ? Theme.Bad : ms < 90 ? Theme.Good : ms < 180 ? Theme.Accent : Theme.Bad;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Theme.Smooth(g);
            Theme.FillRound(g, Theme.Surface, new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), Theme.F(10));
            TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
            int x = Theme.S(14);
            int chart = Theme.S(92);
            int right = Width - Theme.S(14) - chart - Theme.S(10);
            Font small = Theme.Font(8.5f, false);
            Font bold = Theme.Font(9.75f, true);
            Theme.DrawText(g, "Discord", small, new Rectangle(x, 0, right - x, Height), Theme.Muted, flags);
            x += Theme.TextWidth("Discord", small) + Theme.S(8);
            string value = stats.Samples == 0 ? Lang.T("lat.wait") : stats.Ms < 0 ? Lang.T("lat.none") : stats.Ms + " ms";
            Theme.DrawText(g, value, bold, new Rectangle(x, 0, right - x, Height), stats.Samples == 0 ? Theme.Faint : Grade(stats.Ms), flags);
            x += Theme.TextWidth(value, bold) + Theme.S(8);
            if (stats.Samples > 1 && stats.Ms >= 0 && x < right)
            {
                Theme.DrawText(g, Lang.F("lat.detail", stats.Jitter, Lang.F("fmt.percent", "", stats.Loss)), small, new Rectangle(x, 0, right - x, Height), stats.Loss > 0 ? Theme.Accent : Theme.Muted, flags);
            }
            DrawChart(g, new RectangleF(Width - Theme.S(14) - chart, Theme.F(9), chart, Height - Theme.F(18)));
        }

        void DrawChart(Graphics g, RectangleF r)
        {
            if (samples.Length < 2) return;
            int low = int.MaxValue;
            int high = 0;
            foreach (int v in samples)
            {
                if (v < 0) continue;
                low = Math.Min(low, v);
                high = Math.Max(high, v);
            }
            if (low == int.MaxValue) low = 0;
            float span = Math.Max(20, high - low);
            float step = r.Width / (LatencyMonitor.Window - 1);
            float x = r.Right - step * (samples.Length - 1);
            List<PointF> line = new List<PointF>();
            using (Pen pen = new Pen(Grade(stats.Ms), Theme.F(1.6f)))
            using (Pen lost = new Pen(Theme.Bad, Theme.F(1.6f)))
            {
                pen.LineJoin = LineJoin.Round;
                for (int i = 0; i <= samples.Length; i++)
                {
                    if (i < samples.Length && samples[i] >= 0)
                    {
                        line.Add(new PointF(x + step * i, r.Bottom - (samples[i] - low) / span * r.Height));
                        continue;
                    }
                    if (line.Count > 1) g.DrawLines(pen, line.ToArray());
                    line.Clear();
                    if (i < samples.Length) g.DrawLine(lost, x + step * i, r.Bottom - Theme.F(5), x + step * i, r.Bottom);
                }
            }
        }
    }

    internal sealed class HomePage : PageBase
    {
        readonly LatencyStrip latency = new LatencyStrip();
        readonly EventHandler latencyChanged;
        readonly PowerButton power = new PowerButton();
        readonly TextLabel title = new TextLabel("", Theme.Font(15f, true), Theme.Text);
        readonly TextLabel subtitle = new TextLabel("", Theme.Font(9.5f, false), Theme.Muted);
        readonly TextLabel notice = new TextLabel("", Theme.Font(9f, false), Theme.Muted);
        readonly Selector isp = new Selector(Lang.T("home.isp"), false);
        readonly InfoCard card = new InfoCard();
        readonly FlatButton find = new FlatButton(Lang.T("home.find"), false);
        readonly TextLabel stats = new TextLabel("", Theme.Font(8.5f, false), Theme.Faint);

        public event EventHandler OpenStrategies;

        public HomePage(Controller ctl) : base(ctl)
        {
            title.Flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
            subtitle.Flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
            notice.Flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis;
            stats.Flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
            foreach (Isp i in Isp.All) isp.Add(i.Id, i.Name);
            card.Caption = Lang.T("home.method");
            power.Click += delegate { Ctl.Toggle(); };
            card.Click += delegate
            {
                EventHandler h = OpenStrategies;
                if (h != null) h(this, EventArgs.Empty);
            };
            find.Click += delegate { Ctl.AutoTest(); };
            notice.Click += delegate
            {
                string available = Ctl.UpdateAvailable;
                if (available.Length > 0 && notice.Text.IndexOf(available, StringComparison.Ordinal) >= 0) Updater.OpenPage();
            };
            isp.Changed += delegate
            {
                Isp chosen = Isp.Find(isp.Value);
                Ctl.Config.Isp = chosen.Id;
                bool reload = false;
                if (string.IsNullOrEmpty(Ctl.Config.Best) && Ctl.Config.Strategy != chosen.Recommended)
                {
                    Ctl.Config.Strategy = chosen.Recommended;
                    Ctl.Config.StrategyNet = "";
                    reload = true;
                }
                Ctl.Notice = Lang.F("home.ispnote", chosen.Name, Strategy.Find(chosen.Recommended, Ctl.Config).Name);
                Ctl.NoticeIsError = false;
                Ctl.Save(reload);
            };
            power.Size = new Size(Theme.S(140), Theme.S(140));
            latencyChanged = delegate { latency.Show(Ctl.Latency.Samples); };
            ctl.LatencyChanged += latencyChanged;
            latency.Show(ctl.Latency.Samples);
            Controls.AddRange(new Control[] { power, title, subtitle, notice, isp, card, find, latency, stats });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) Ctl.LatencyChanged -= latencyChanged;
            base.Dispose(disposing);
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            int w = ClientSize.Width;
            int ps = power.Width;
            power.Location = new Point((w - ps) / 2, Theme.S(4));
            int y = power.Bottom + Theme.S(4);
            title.SetBounds(0, y, w, Theme.S(32));
            y += Theme.S(32);
            subtitle.SetBounds(0, y, w, Theme.S(22));
            y += Theme.S(26);
            notice.SetBounds(Theme.S(8), y, w - Theme.S(16), Theme.S(38));
            y += Theme.S(44);
            isp.SetBounds(0, y, w, isp.Height);
            y += isp.Height + Theme.S(10);
            card.SetBounds(0, y, w, card.Height);
            y += card.Height + Theme.S(10);
            find.SetBounds(0, y, w, find.Height);
            y += find.Height + Theme.S(10);
            latency.SetBounds(0, y, w, latency.Height);
            y += latency.Height + Theme.S(4);
            stats.SetBounds(0, y, w, Theme.S(22));
        }

        public override void Sync()
        {
            AppConfig cfg = Ctl.Config;
            bool running = Ctl.Status.Running;
            power.Enabled = !Ctl.Busy;
            string mode = Ctl.Runtime.ServiceMode ? " · " + Lang.T("home.service") : "";
            power.State = Ctl.Busy || Ctl.Status.Healing ? 2 : running ? 1 : 0;
            if (Ctl.Busy)
            {
                title.Set(Lang.T(Ctl.Scanning ? "home.scanning" : Ctl.Testing ? "home.testing" : Ctl.Reporting ? "home.reporting" : "home.wait"), Theme.Text);
                subtitle.Set(Ctl.BusyText, Theme.Muted);
            }
            else if (Ctl.Status.Healing)
            {
                title.Set(Lang.T("home.healing"), Theme.Accent);
                subtitle.Set(Lang.T("home.healingsub"), Theme.Muted);
            }
            else if (running)
            {
                title.Set(Lang.T("home.on"), Theme.Accent);
                subtitle.Set(TargetSummary(cfg) + " · " + Strategy.Find(Ctl.Status.Strategy.Length > 0 ? Ctl.Status.Strategy : cfg.Strategy, cfg).Name + mode, Theme.Muted);
            }
            else
            {
                title.Set(Lang.T("home.off"), Theme.Text);
                subtitle.Set(Lang.T("home.offsub") + mode, Theme.Muted);
            }
            string text = Ctl.Notice;
            bool error = Ctl.NoticeIsError;
            if (text.Length == 0 && !running && !Ctl.Busy && Ctl.Status.Error.Length > 0)
            {
                text = Ctl.Status.Error;
                error = true;
            }
            if (text.Length == 0 && Ctl.UpdateAvailable.Length > 0)
            {
                text = Lang.F("upd.available", Ctl.UpdateAvailable);
                error = false;
            }
            bool update = !error && Ctl.UpdateAvailable.Length > 0 && text.IndexOf(Ctl.UpdateAvailable, StringComparison.Ordinal) >= 0;
            notice.Set(text, error ? Theme.Bad : update ? Theme.Accent : Theme.Muted);
            notice.Cursor = update ? Cursors.Hand : Cursors.Default;
            isp.Value = Isp.Find(cfg.Isp).Id;
            isp.Enabled = !Ctl.Busy;
            Strategy s = Strategy.Find(cfg.Strategy, cfg);
            card.Value = s.Name;
            if (cfg.Best == s.Id && s.Id.Length > 0)
            {
                card.Badge = Lang.T("badge.best");
                card.BadgeFore = Theme.Good;
                card.BadgeBack = Theme.GoodSoft;
            }
            else if (Isp.Find(cfg.Isp).Recommended == s.Id)
            {
                card.Badge = Lang.T("badge.recommended");
                card.BadgeFore = Theme.Accent;
                card.BadgeBack = Theme.AccentSoft;
            }
            else
            {
                card.Badge = "";
            }
            card.Invalidate();
            find.Enabled = !Ctl.Busy && !Ctl.Status.Healing;
            find.Text = Lang.T(Ctl.Testing ? "home.testingdots" : "home.find");
            if (running)
            {
                StatusSnapshot st = Ctl.Status;
                string line = Lang.F("home.stats", st.Shaped, st.Dns);
                if (st.Quic > 0) line += "  ·  QUIC " + st.Quic;
                if (st.Lan) line += "  ·  " + Lang.F("home.lanstats", st.LanConnections);
                stats.Set(line, Theme.Faint);
            }
            else
            {
                stats.Set("", Theme.Faint);
            }
        }

        static string TargetSummary(AppConfig cfg)
        {
            List<string> names = new List<string>();
            foreach (TargetApp t in cfg.Targets)
            {
                if (t.Enabled) names.Add(t.Name);
            }
            if (names.Count == 0) return Lang.T("home.notargets");
            if (names.Count == 1) return names[0];
            return Lang.F("home.andmore", names[0], names.Count - 1);
        }
    }
}
