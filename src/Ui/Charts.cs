using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace EclipseConnection
{
    internal sealed class ChartTick
    {
        public readonly float At;
        public readonly string Text;

        public ChartTick(float at, string text)
        {
            At = at;
            Text = text;
        }
    }

    internal sealed class ChartData
    {
        public double[] Values = new double[0];
        public double[] Low;
        public double[] High;
        public bool[] Lost;
        public string[] Names = new string[0];
        public List<ChartTick> Ticks = new List<ChartTick>();
        public double MinTop = 1;
        public double Top;
        public string Summary = "";
        public Func<double, string> Format = delegate(double v) { return v.ToString("0", Lang.Culture); };
        public Func<int, string> Detail;
        public int Slots;

        public bool Has(int i)
        {
            return i >= 0 && i < Values.Length && !double.IsNaN(Values[i]);
        }

        public bool Empty
        {
            get
            {
                for (int i = 0; i < Values.Length; i++)
                {
                    if (Has(i)) return false;
                }
                return true;
            }
        }
    }

    internal sealed class TimeChart : Canvas
    {
        readonly string title;
        readonly bool bars;
        readonly Color color;
        ChartData data = new ChartData();
        int hovered = -1;

        public TimeChart(string title, bool bars, Color color)
        {
            this.title = title;
            this.bars = bars;
            this.color = color;
            Height = Theme.S(112);
        }

        public void Show(ChartData next)
        {
            data = next;
            if (hovered >= data.Values.Length) hovered = -1;
            Invalidate();
        }

        internal static double Nice(double value)
        {
            double power = Math.Pow(10, Math.Floor(Math.Log10(value)));
            foreach (double step in new double[] { 1, 1.5, 2, 3, 4, 5, 6, 8, 10 })
            {
                if (value <= step * power * 1.0001) return step * power;
            }
            return 10 * power;
        }

        internal double Ceiling()
        {
            if (data.Top > 0) return data.Top;
            double most = 0;
            List<double> highs = new List<double>();
            for (int i = 0; i < data.Values.Length; i++)
            {
                if (!data.Has(i)) continue;
                most = Math.Max(most, data.Values[i]);
                if (data.High != null && !double.IsNaN(data.High[i])) highs.Add(data.High[i]);
            }
            double top = most * (data.High == null ? 1 : 1.2);
            if (highs.Count > 0)
            {
                highs.Sort();
                top = Math.Max(top, Math.Min(highs[(highs.Count - 1) * 9 / 10], most * 8));
            }
            return Nice(Math.Max(data.MinTop, top));
        }

        int Slots
        {
            get { return Math.Max(1, Math.Max(data.Slots, data.Values.Length)); }
        }

        RectangleF Plot()
        {
            float left = Theme.F(42);
            float top = Theme.F(32);
            return new RectangleF(left, top, Width - left - Theme.F(14), Height - top - Theme.F(22));
        }

        float X(RectangleF r, int i)
        {
            int shift = Slots - data.Values.Length;
            return r.X + r.Width * (i + shift + 0.5f) / Slots;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            RectangleF r = Plot();
            int best = -1;
            float near = Math.Max(Theme.F(14), r.Width / Slots);
            for (int i = 0; i < data.Values.Length; i++)
            {
                if (!data.Has(i) && (data.Lost == null || !data.Lost[i])) continue;
                float d = Math.Abs(X(r, i) - e.X);
                if (d > near) continue;
                near = d;
                best = i;
            }
            if (best == hovered) return;
            hovered = best;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hovered = -1;
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Theme.Smooth(g);
            Theme.FillRound(g, Theme.Surface, new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), Theme.F(10));
            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
            int pad = Theme.S(14);
            Font small = Theme.Font(8.5f, false);
            Font bold = Theme.Font(8.75f, true);
            bool over = hovered >= 0 && hovered < data.Values.Length;
            string value = over ? Describe(hovered) : data.Summary;
            int valueWidth = Math.Min(Theme.TextWidth(value, bold), Width - pad * 2 - Theme.S(60));
            Theme.DrawText(g, value, bold, new Rectangle(Width - pad - valueWidth, Theme.S(7), valueWidth, Theme.S(20)), Theme.Text, flags | TextFormatFlags.Right);
            Theme.DrawText(g, title, small, new Rectangle(pad, Theme.S(7), Width - pad * 2 - valueWidth - Theme.S(8), Theme.S(20)), Theme.Muted, flags | TextFormatFlags.Left);
            RectangleF r = Plot();
            if (data.Empty && data.Lost == null)
            {
                Theme.DrawText(g, Lang.T("chart.empty"), small, Rectangle.Round(r), Theme.Faint, flags | TextFormatFlags.HorizontalCenter);
                return;
            }
            double top = Ceiling();
            Font axis = Theme.Font(7.5f, false);
            using (Pen grid = new Pen(Theme.Border, 1f))
            {
                for (int i = 0; i <= 2; i++)
                {
                    float y = r.Bottom - r.Height * i / 2f;
                    g.DrawLine(grid, r.X, y, r.Right, y);
                    if (i == 1) continue;
                    Theme.DrawText(g, data.Format(top * i / 2), axis, new Rectangle(0, (int)y - Theme.S(8), (int)r.X - Theme.S(5), Theme.S(16)), Theme.Faint, flags | TextFormatFlags.Right);
                }
            }
            foreach (ChartTick t in data.Ticks)
            {
                int w = Theme.TextWidth(t.Text, axis) + Theme.S(4);
                int x = (int)(r.X + r.Width * t.At) - w / 2;
                x = Math.Max((int)r.X - Theme.S(4), Math.Min(Width - Theme.S(8) - w, x));
                Theme.DrawText(g, t.Text, axis, new Rectangle(x, (int)r.Bottom + Theme.S(3), w, Theme.S(15)), Theme.Faint, flags | TextFormatFlags.HorizontalCenter);
            }
            if (bars) DrawBars(g, r, top);
            else DrawLine(g, r, top);
            if (data.Lost != null)
            {
                using (Pen lost = new Pen(Theme.Bad, Theme.F(2)))
                {
                    for (int i = 0; i < data.Lost.Length; i++)
                    {
                        if (data.Lost[i]) g.DrawLine(lost, X(r, i), r.Bottom - Theme.F(8), X(r, i), r.Bottom);
                    }
                }
            }
            if (!over) return;
            float at = X(r, hovered);
            using (Pen cross = new Pen(Theme.Faint, 1f))
            {
                g.DrawLine(cross, at, r.Y, at, r.Bottom);
            }
            if (!bars && data.Has(hovered)) Dot(g, at, Y(r, data.Values[hovered], top), Theme.F(4));
        }

        string Describe(int i)
        {
            string name = i < data.Names.Length ? data.Names[i] + "  ·  " : "";
            if (data.Lost != null && data.Lost[i]) return name + Lang.T("lat.none");
            if (!data.Has(i)) return name + Lang.T("chart.nodata");
            return name + (data.Detail != null ? data.Detail(i) : data.Format(data.Values[i]));
        }

        static float Y(RectangleF r, double v, double top)
        {
            return r.Bottom - (float)(r.Height * Math.Max(0, Math.Min(1, v / top)));
        }

        void Dot(Graphics g, float x, float y, float radius)
        {
            using (SolidBrush ring = new SolidBrush(Theme.Surface))
            using (SolidBrush fill = new SolidBrush(color))
            {
                float o = radius + Theme.F(2);
                g.FillEllipse(ring, x - o, y - o, o * 2, o * 2);
                g.FillEllipse(fill, x - radius, y - radius, radius * 2, radius * 2);
            }
        }

        void DrawBars(Graphics g, RectangleF r, double top)
        {
            float slot = r.Width / Slots;
            float width = Math.Max(1f, Math.Min(Theme.F(18), slot - Theme.F(slot > 6 ? 2 : 0.5f)));
            for (int i = 0; i < data.Values.Length; i++)
            {
                if (!data.Has(i) || data.Values[i] <= 0) continue;
                float y = Math.Min(Y(r, data.Values[i], top), r.Bottom - Theme.F(2));
                RectangleF bar = new RectangleF(X(r, i) - width / 2, y, width, r.Bottom - y);
                Color fill = i == hovered ? ControlPaint.Light(color, 0.4f) : color;
                float radius = Math.Min(Theme.F(4), Math.Min(width / 2, bar.Height));
                using (GraphicsPath path = new GraphicsPath())
                using (SolidBrush b = new SolidBrush(fill))
                {
                    if (radius < 1)
                    {
                        path.AddRectangle(bar);
                    }
                    else
                    {
                        path.AddArc(bar.X, bar.Y, radius * 2, radius * 2, 180, 90);
                        path.AddArc(bar.Right - radius * 2, bar.Y, radius * 2, radius * 2, 270, 90);
                        path.AddLine(bar.Right, bar.Bottom, bar.X, bar.Bottom);
                        path.CloseFigure();
                    }
                    g.FillPath(b, path);
                }
            }
        }

        void DrawLine(Graphics g, RectangleF r, double top)
        {
            List<PointF> line = new List<PointF>();
            List<PointF> under = new List<PointF>();
            bool band = data.Low != null && data.High != null;
            using (SolidBrush soft = new SolidBrush(Color.FromArgb(46, color)))
            using (Pen pen = new Pen(color, Theme.F(2)))
            {
                pen.LineJoin = LineJoin.Round;
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                List<PointF> over = new List<PointF>();
                for (int i = 0; i <= data.Values.Length; i++)
                {
                    if (data.Has(i))
                    {
                        float x = X(r, i);
                        line.Add(new PointF(x, Y(r, data.Values[i], top)));
                        if (band)
                        {
                            over.Add(new PointF(x, Y(r, data.High[i], top)));
                            under.Add(new PointF(x, Y(r, data.Low[i], top)));
                        }
                        continue;
                    }
                    if (line.Count > 1)
                    {
                        if (band)
                        {
                            under.Reverse();
                            over.AddRange(under);
                            g.FillPolygon(soft, over.ToArray());
                        }
                        g.DrawLines(pen, line.ToArray());
                    }
                    else if (line.Count == 1)
                    {
                        Dot(g, line[0].X, line[0].Y, Theme.F(2.5f));
                    }
                    line.Clear();
                    over.Clear();
                    under.Clear();
                }
            }
        }
    }

    internal sealed class Segments : Canvas
    {
        readonly string[] items;
        int selected;
        int hover = -1;

        public event EventHandler SelectedChanged;

        public Segments(params string[] items)
        {
            this.items = items;
            Height = Theme.S(34);
            Cursor = Cursors.Hand;
        }

        public int Selected
        {
            get { return selected; }
            set
            {
                if (selected == value || value < 0 || value >= items.Length) return;
                selected = value;
                Invalidate();
                EventHandler h = SelectedChanged;
                if (h != null) h(this, EventArgs.Empty);
            }
        }

        int IndexAt(int x)
        {
            return Math.Max(0, Math.Min(items.Length - 1, x * items.Length / Math.Max(1, Width)));
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int i = IndexAt(e.X);
            if (i != hover)
            {
                hover = i;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hover = -1;
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) Selected = IndexAt(e.X);
            base.OnMouseClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Theme.Smooth(g);
            Theme.FillRound(g, Theme.Surface, new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), Theme.F(9));
            float pad = Theme.F(3);
            float w = (Width - pad * 2) / items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                RectangleF r = new RectangleF(pad + w * i, pad, w, Height - pad * 2);
                bool active = i == selected;
                if (active) Theme.FillRound(g, Theme.SurfaceActive, r, Theme.F(7));
                Theme.DrawText(g, items[i], Theme.Font(9f, active), Rectangle.Round(r), active || i == hover ? Theme.Text : Theme.Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }
        }
    }
}
