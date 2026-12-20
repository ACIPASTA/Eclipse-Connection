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

    internal sealed class HomePage : PageBase
    {
        readonly PowerButton power = new PowerButton();
        readonly TextLabel title = new TextLabel("", Theme.Font(15f, true), Theme.Text);
        readonly TextLabel subtitle = new TextLabel("", Theme.Font(9.5f, false), Theme.Muted);
        readonly TextLabel notice = new TextLabel("", Theme.Font(9f, false), Theme.Muted);
        readonly Selector isp = new Selector("Sağlayıcı", false);
        readonly InfoCard card = new InfoCard();
        readonly FlatButton find = new FlatButton("En iyi yöntemi otomatik bul", false);
        readonly TextLabel stats = new TextLabel("", Theme.Font(8.5f, false), Theme.Faint);

        public event EventHandler OpenStrategies;

        public HomePage(Controller ctl) : base(ctl)
        {
            title.Flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
            subtitle.Flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
            notice.Flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis;
            stats.Flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
            foreach (Isp i in Isp.All) isp.Add(i.Id, i.Name);
            card.Caption = "Yöntem";
            power.Click += delegate { Ctl.Toggle(); };
            card.Click += delegate
            {
                EventHandler h = OpenStrategies;
                if (h != null) h(this, EventArgs.Empty);
            };
            find.Click += delegate { Ctl.AutoTest(); };
            isp.Changed += delegate
            {
                Isp chosen = Isp.Find(isp.Value);
                Ctl.Config.Isp = chosen.Id;
                bool reload = false;
                if (string.IsNullOrEmpty(Ctl.Config.Best) && Ctl.Config.Strategy != chosen.Recommended)
                {
                    Ctl.Config.Strategy = chosen.Recommended;
                    reload = true;
                }
                Ctl.Notice = chosen.Name + " için önerilen yöntem: " + Strategy.Find(chosen.Recommended, Ctl.Config).Name + ".";
                Ctl.NoticeIsError = false;
                Ctl.Save(reload);
            };
            Controls.AddRange(new Control[] { power, title, subtitle, notice, isp, card, find, stats });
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
            y += card.Height + Theme.S(14);
            find.SetBounds(0, y, w, find.Height);
            y += find.Height + Theme.S(10);
            stats.SetBounds(0, y, w, Theme.S(22));
        }

        public override void Sync()
        {
            AppConfig cfg = Ctl.Config;
            bool running = Ctl.Status.Running;
            power.State = Ctl.Busy ? 2 : running ? 1 : 0;
            power.Enabled = !Ctl.Busy;
            string mode = Ctl.Runtime.ServiceMode ? " · Servis" : "";
            if (Ctl.Busy)
            {
                title.Set(Ctl.Testing ? "Test ediliyor" : "Lütfen bekleyin", Theme.Text);
                subtitle.Set(Ctl.BusyText, Theme.Muted);
            }
            else if (running)
            {
                title.Set("Koruma açık", Theme.Accent);
                subtitle.Set(TargetSummary(cfg) + " · " + Strategy.Find(cfg.Strategy, cfg).Name + mode, Theme.Muted);
            }
            else
            {
                title.Set("Koruma kapalı", Theme.Text);
                subtitle.Set("Açmak için düğmeye tıklayın" + mode, Theme.Muted);
            }
            string text = Ctl.Notice;
            bool error = Ctl.NoticeIsError;
            if (text.Length == 0 && !running && !Ctl.Busy && Ctl.Status.Error.Length > 0)
            {
                text = Ctl.Status.Error;
                error = true;
            }
            notice.Set(text, error ? Theme.Bad : Theme.Muted);
            isp.Value = Isp.Find(cfg.Isp).Id;
            isp.Enabled = !Ctl.Busy;
            Strategy s = Strategy.Find(cfg.Strategy, cfg);
            card.Value = s.Name;
            if (cfg.Best == s.Id && s.Id.Length > 0)
            {
                card.Badge = "EN İYİ";
                card.BadgeFore = Theme.Good;
                card.BadgeBack = Theme.GoodSoft;
            }
            else if (Isp.Find(cfg.Isp).Recommended == s.Id)
            {
                card.Badge = "ÖNERİLEN";
                card.BadgeFore = Theme.Accent;
                card.BadgeBack = Theme.AccentSoft;
            }
            else
            {
                card.Badge = "";
            }
            card.Invalidate();
            find.Enabled = !Ctl.Busy;
            find.Text = Ctl.Testing ? "Test ediliyor…" : "En iyi yöntemi otomatik bul";
            if (running)
            {
                StatusSnapshot st = Ctl.Status;
                string line = "İşlenen bağlantı " + st.Shaped + "  ·  Güvenli DNS " + st.Dns;
                if (st.Quic > 0) line += "  ·  QUIC " + st.Quic;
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
            if (names.Count == 0) return "Hedef program yok";
            if (names.Count == 1) return names[0];
            return names[0] + " ve " + (names.Count - 1) + " program";
        }
    }
}
