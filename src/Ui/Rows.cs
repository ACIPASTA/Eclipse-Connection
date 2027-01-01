using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace EclipseConnection
{
    internal sealed class SectionLabel : Canvas
    {
        public SectionLabel(string text)
        {
            Text = text;
            Height = Theme.S(36);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            Rectangle r = new Rectangle(Theme.S(4), Theme.S(12), Width - Theme.S(8), Height - Theme.S(12));
            Theme.DrawText(e.Graphics, Text.ToUpper(Lang.Culture), Theme.Font(8f, true), r, Theme.Faint, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    internal sealed class SettingRow : Canvas
    {
        public readonly string Title;
        public string Description;
        public Color DescriptionColor = Theme.Muted;
        public readonly Control Accessory;

        public void Describe(string text, Color color)
        {
            if (Description == text && DescriptionColor == color) return;
            Description = text;
            DescriptionColor = color;
            Invalidate();
        }

        public SettingRow(string title, string description, Control accessory)
        {
            Title = title;
            Description = description;
            Accessory = accessory;
            Height = Theme.S(string.IsNullOrEmpty(description) ? 50 : 62);
            if (accessory != null)
            {
                accessory.BackColor = BackColor;
                Controls.Add(accessory);
            }
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (Accessory != null) Accessory.Location = new Point(Width - Accessory.Width - Theme.S(4), (Height - Accessory.Height) / 2);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            int left = Theme.S(4);
            int right = (Accessory != null ? Accessory.Left - Theme.S(14) : Width) - left;
            TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
            if (string.IsNullOrEmpty(Description))
            {
                Theme.DrawText(g, Title, Theme.Font(9.75f, false), new Rectangle(left, 0, right, Height), Theme.Text, flags | TextFormatFlags.VerticalCenter);
            }
            else
            {
                Theme.DrawText(g, Title, Theme.Font(9.75f, false), new Rectangle(left, Theme.S(11), right, Theme.S(20)), Theme.Text, flags);
                Theme.DrawText(g, Description, Theme.Font(8.5f, false), new Rectangle(left, Theme.S(33), right, Theme.S(18)), DescriptionColor, flags);
            }
            using (Pen p = new Pen(Theme.Border))
            {
                g.DrawLine(p, left, Height - 1, Width - left, Height - 1);
            }
        }
    }

    internal sealed class MetricStrip : Canvas
    {
        readonly string[] captions;
        string[] values;

        public MetricStrip(params string[] captions)
        {
            this.captions = captions;
            values = Array.ConvertAll<string, string>(captions, delegate { return "—"; });
            Height = Theme.S(54);
        }

        public void Show(params string[] texts)
        {
            values = texts;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Theme.Smooth(g);
            Theme.FillRound(g, Theme.Surface, new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), Theme.F(10));
            TextFormatFlags flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
            for (int i = 0; i < captions.Length && i < values.Length; i++)
            {
                int x = Width * i / captions.Length;
                int w = Width * (i + 1) / captions.Length - x;
                Theme.DrawText(g, captions[i], Theme.Font(8f, false), new Rectangle(x, Theme.S(7), w, Theme.S(17)), Theme.Muted, flags);
                Theme.DrawText(g, values[i], Theme.Font(11f, true), new Rectangle(x, Theme.S(24), w, Theme.S(22)), Theme.Text, flags);
            }
        }
    }

    internal sealed class StrategyRow : Canvas
    {
        public Strategy Item;
        public bool Selected;
        public bool Recommended;
        public bool Best;
        public TestRecord Result;

        public StrategyRow(Strategy item)
        {
            Item = item;
            Height = Theme.S(66);
            Cursor = Cursors.Hand;
        }

        static int Pill(Graphics g, string text, int x, int y, Color fore, Color back)
        {
            Font f = Theme.Font(7f, true);
            int w = Theme.TextWidth(text, f) + Theme.S(12);
            int h = Theme.S(18);
            Theme.FillRound(g, back, new RectangleF(x, y, w, h), h / 2f);
            Theme.DrawText(g, text, f, new Rectangle(x, y, w, h), fore, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            return w;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Theme.Smooth(g);
            RectangleF card = new RectangleF(0.5f, Theme.F(3), Width - 1f, Height - Theme.F(6));
            Theme.FillRound(g, Selected ? Theme.SurfaceHover : (Hover ? Theme.Surface : Theme.Back), card, Theme.F(10));
            if (Selected) Theme.DrawRound(g, Theme.Accent, card, Theme.F(10), Theme.F(1.2f));
            float cy = Height / 2f;
            float rx = Theme.F(20);
            float rr = Theme.F(8);
            using (Pen p = new Pen(Selected ? Theme.Accent : Theme.Faint, Theme.F(1.6f)))
            {
                g.DrawEllipse(p, rx - rr, cy - rr, rr * 2, rr * 2);
            }
            if (Selected)
            {
                float d = rr * 0.55f;
                using (SolidBrush b = new SolidBrush(Theme.Accent))
                {
                    g.FillEllipse(b, rx - d, cy - d, d * 2, d * 2);
                }
            }
            string result = "";
            Color resultColor = Theme.Muted;
            if (Result != null)
            {
                result = Result.Ok ? Result.Ms + " ms" : Lang.T("row.failed");
                resultColor = Result.Ok ? Theme.Good : Theme.Bad;
            }
            Font resultFont = Theme.Font(8.5f, true);
            int resultWidth = result.Length > 0 ? Theme.TextWidth(result, resultFont) : 0;
            int right = Width - Theme.S(14);
            if (resultWidth > 0) Theme.DrawText(g, result, resultFont, new Rectangle(right - resultWidth, 0, resultWidth, Height), resultColor, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            int x = Theme.S(40);
            int textRight = right - (resultWidth > 0 ? resultWidth + Theme.S(12) : 0);
            Font nameFont = Theme.Font(10f, true);
            int nameWidth = Math.Min(Theme.TextWidth(Item.Name, nameFont), textRight - x);
            Theme.DrawText(g, Item.Name, nameFont, new Rectangle(x, Theme.S(12), nameWidth, Theme.S(22)), Theme.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            int px = x + nameWidth + Theme.S(8);
            int py = Theme.S(14);
            if (Best && px + Theme.S(50) < textRight) px += Pill(g, Lang.T("badge.best"), px, py, Theme.Good, Theme.GoodSoft) + Theme.S(6);
            if (Recommended && px + Theme.S(70) < textRight) Pill(g, Lang.T("badge.recommended"), px, py, Theme.Accent, Theme.AccentSoft);
            Theme.DrawText(g, Item.Summary, Theme.Font(8.5f, false), new Rectangle(x, Theme.S(36), textRight - x, Theme.S(18)), Theme.Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }

    internal sealed class TargetRow : Canvas
    {
        public readonly TargetApp App;
        public readonly ToggleSwitch Switch = new ToggleSwitch();
        Rectangle removeRect;
        bool removeHover;

        public event EventHandler RemoveClicked;

        public TargetRow(TargetApp app)
        {
            App = app;
            Height = Theme.S(66);
            Switch.On = app.Enabled;
            Switch.BackColor = Theme.Surface;
            Controls.Add(Switch);
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            Switch.Location = new Point(Width - Switch.Width - Theme.S(14), (Height - Switch.Height) / 2);
            int s = Theme.S(28);
            removeRect = App.BuiltIn ? Rectangle.Empty : new Rectangle(Switch.Left - s - Theme.S(10), (Height - s) / 2, s, s);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool h = removeRect.Contains(e.Location);
            if (h != removeHover)
            {
                removeHover = h;
                Cursor = h ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            removeHover = false;
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button == MouseButtons.Left && removeRect.Contains(e.Location))
            {
                EventHandler h = RemoveClicked;
                if (h != null) h(this, EventArgs.Empty);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Theme.Smooth(g);
            RectangleF card = new RectangleF(0.5f, Theme.F(3), Width - 1f, Height - Theme.F(6));
            Theme.FillRound(g, Theme.Surface, card, Theme.F(10));
            int x = Theme.S(16);
            int right = (removeRect.IsEmpty ? Switch.Left : removeRect.Left) - Theme.S(10);
            Theme.DrawText(g, App.Name, Theme.Font(10f, true), new Rectangle(x, Theme.S(12), right - x, Theme.S(22)), App.Enabled ? Theme.Text : Theme.Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            string detail = Lang.F("row.processes", App.Processes.Count);
            if (App.Domains.Count > 0) detail += " · " + Lang.F("row.domains", App.Domains.Count);
            if (App.Processes.Count > 0) detail += " · " + App.Processes[0];
            Theme.DrawText(g, detail, Theme.Font(8.5f, false), new Rectangle(x, Theme.S(36), right - x, Theme.S(18)), Theme.Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            if (!removeRect.IsEmpty)
            {
                if (removeHover) Theme.FillRound(g, Theme.SurfaceActive, removeRect, Theme.F(6));
                float c = removeRect.X + removeRect.Width / 2f;
                float m = removeRect.Y + removeRect.Height / 2f;
                float u = Theme.F(4.5f);
                using (Pen p = new Pen(removeHover ? Theme.Bad : Theme.Faint, Theme.F(1.6f)))
                {
                    p.StartCap = LineCap.Round;
                    p.EndCap = LineCap.Round;
                    g.DrawLine(p, c - u, m - u, c + u, m + u);
                    g.DrawLine(p, c - u, m + u, c + u, m - u);
                }
            }
        }
    }
}
