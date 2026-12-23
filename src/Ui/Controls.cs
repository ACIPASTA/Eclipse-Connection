using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace EclipseConnection
{
    internal class Canvas : Control
    {
        protected bool Hover;
        protected bool Down;

        public Canvas()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            SetStyle(ControlStyles.StandardDoubleClick | ControlStyles.Selectable, false);
            BackColor = Theme.Back;
            ForeColor = Theme.Text;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            Hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            Hover = false;
            Down = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                Down = true;
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            Down = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnTextChanged(EventArgs e)
        {
            Invalidate();
            base.OnTextChanged(e);
        }
    }

    internal sealed class TextLabel : Canvas
    {
        public Color Color = Theme.Text;
        public TextFormatFlags Flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;

        public TextLabel(string text, Font font, Color color)
        {
            Text = text;
            Font = font;
            Color = color;
        }

        public void Set(string text, Color color)
        {
            if (Text == text && Color == color) return;
            Color = color;
            Text = text;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            Theme.DrawText(e.Graphics, Text, Font, ClientRectangle, Color, Flags);
        }
    }

    internal sealed class ToggleSwitch : Canvas
    {
        bool on;

        public event EventHandler Toggled;

        public ToggleSwitch()
        {
            Size = new Size(Theme.S(40), Theme.S(22));
            Cursor = Cursors.Hand;
        }

        public bool On
        {
            get { return on; }
            set
            {
                if (on == value) return;
                on = value;
                Invalidate();
            }
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (!Enabled) return;
            on = !on;
            Invalidate();
            EventHandler h = Toggled;
            if (h != null) h(this, EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Theme.Smooth(g);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Color track;
            if (!Enabled) track = Theme.Border;
            else if (on) track = Hover ? Theme.AccentHover : Theme.Accent;
            else track = Hover ? Theme.SurfaceActive : Theme.Border;
            Theme.FillRound(g, track, r, r.Height / 2f);
            float pad = Theme.F(3f);
            float d = r.Height - pad * 2;
            float x = on ? r.Right - pad - d : r.X + pad;
            using (SolidBrush b = new SolidBrush(on ? Theme.Back : (Enabled ? Theme.Text : Theme.Faint)))
            {
                g.FillEllipse(b, x, r.Y + pad, d, d);
            }
        }
    }

    internal sealed class FlatButton : Canvas
    {
        public bool Primary;

        public FlatButton(string text, bool primary)
        {
            Text = text;
            Primary = primary;
            Cursor = Cursors.Hand;
            Height = Theme.S(38);
            Font = Theme.Font(9.5f, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Theme.Smooth(g);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Color fill;
            Color fore;
            if (Primary)
            {
                fill = !Enabled ? Theme.SurfaceActive : Down ? Theme.AccentDown : Hover ? Theme.AccentHover : Theme.Accent;
                fore = Enabled ? Theme.Back : Theme.Faint;
            }
            else
            {
                fill = !Enabled ? Theme.Surface : Down ? Theme.SurfaceActive : Hover ? Theme.SurfaceHover : Theme.Surface;
                fore = Enabled ? Theme.Text : Theme.Faint;
            }
            Theme.FillRound(g, fill, r, Theme.F(9));
            if (!Primary) Theme.DrawRound(g, Theme.Border, r, Theme.F(9), 1f);
            Theme.DrawText(g, Text, Font, ClientRectangle, fore, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }

    internal sealed class PowerButton : Canvas
    {
        int state;

        public PowerButton()
        {
            Cursor = Cursors.Hand;
            Size = new Size(Theme.S(168), Theme.S(168));
        }

        public int State
        {
            get { return state; }
            set
            {
                if (state == value) return;
                state = value;
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Theme.Smooth(g);
            float size = Math.Min(Width, Height);
            float cx = Width / 2f;
            float cy = Height / 2f;
            float ring = size / 2f - Theme.F(16);
            bool on = state == 1;
            bool busy = state == 2;
            if (on)
            {
                for (int i = 7; i >= 1; i--)
                {
                    float rr = ring + Theme.F(2f) * i;
                    int alpha = 8 + (7 - i) * 6;
                    using (Pen p = new Pen(Color.FromArgb(alpha, Theme.Accent), Theme.F(2.2f)))
                    {
                        g.DrawEllipse(p, cx - rr, cy - rr, rr * 2, rr * 2);
                    }
                }
            }
            float disc = ring - Theme.F(1.5f);
            Color discColor = on ? Color.FromArgb(17, 16, 14) : (Hover && !busy ? Theme.SurfaceHover : Theme.Surface);
            using (SolidBrush b = new SolidBrush(discColor))
            {
                g.FillEllipse(b, cx - disc, cy - disc, disc * 2, disc * 2);
            }
            Color ringColor = on ? (Hover ? Theme.AccentHover : Theme.Accent) : (Hover && !busy ? Theme.Faint : Theme.Border);
            using (Pen p = new Pen(ringColor, Theme.F(3f)))
            {
                if (busy) p.DashPattern = new float[] { 2f, 2f };
                g.DrawEllipse(p, cx - ring, cy - ring, ring * 2, ring * 2);
            }
            float gr = ring * 0.34f;
            Color glyph = on ? Theme.Accent : busy ? Theme.Faint : (Hover ? Theme.Text : Theme.Muted);
            using (Pen p = new Pen(glyph, Theme.F(3.4f)))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                g.DrawArc(p, cx - gr, cy - gr, gr * 2, gr * 2, -58, 296);
                g.DrawLine(p, cx, cy - gr * 1.22f, cx, cy - gr * 0.18f);
            }
        }
    }

    internal sealed class NavBar : Canvas
    {
        readonly string[] items;
        int selected;
        int hover = -1;

        public event EventHandler SelectedChanged;

        public NavBar(params string[] items)
        {
            this.items = items;
            Height = Theme.S(44);
            Cursor = Cursors.Hand;
        }

        public int Selected
        {
            get { return selected; }
            set
            {
                if (selected == value) return;
                selected = value;
                Invalidate();
                EventHandler h = SelectedChanged;
                if (h != null) h(this, EventArgs.Empty);
            }
        }

        internal Rectangle ItemBounds(int index)
        {
            int left = Theme.S(12);
            int room = Math.Max(1, Width - left * 2);
            int total = 0;
            int[] widths = new int[items.Length];
            for (int i = 0; i < items.Length; i++)
            {
                widths[i] = Theme.TextWidth(items[i], Theme.Font(9.5f, true));
                total += widths[i];
            }
            float pad = Math.Max(0, room - total) / (float)items.Length;
            float x = left;
            for (int i = 0; i < index; i++) x += widths[i] + pad;
            return new Rectangle((int)x, 0, (int)(x + widths[index] + pad) - (int)x, Height - Theme.S(3));
        }

        int IndexAt(int x)
        {
            for (int i = 0; i < items.Length; i++)
            {
                if (x < ItemBounds(i).Right) return i;
            }
            return items.Length - 1;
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
            using (Pen line = new Pen(Theme.Border))
            {
                g.DrawLine(line, 0, Height - 1, Width, Height - 1);
            }
            for (int i = 0; i < items.Length; i++)
            {
                Rectangle r = ItemBounds(i);
                bool active = i == selected;
                Font f = active ? Theme.Font(9.5f, true) : Theme.Font(9.5f, false);
                Color c = active || i == hover ? Theme.Text : Theme.Muted;
                Theme.DrawText(g, items[i], f, r, c, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
                if (active)
                {
                    int tw = Theme.TextWidth(items[i], f);
                    int x = r.X + (r.Width - tw) / 2;
                    using (SolidBrush b = new SolidBrush(Theme.Accent))
                    {
                        g.FillRectangle(b, x, Height - Theme.S(3), tw, Theme.S(2));
                    }
                }
            }
        }
    }

    internal sealed class Selector : Canvas
    {
        readonly List<string> values = new List<string>();
        readonly List<string> texts = new List<string>();
        string value = "";
        public string Label;
        public bool Compact;

        public event EventHandler Changed;

        public Selector(string label, bool compact)
        {
            Label = label;
            Compact = compact;
            Height = Theme.S(compact ? 34 : 46);
            Cursor = Cursors.Hand;
        }

        public void Add(string itemValue, string itemText)
        {
            values.Add(itemValue);
            texts.Add(itemText);
            Invalidate();
        }

        public void Clear()
        {
            values.Clear();
            texts.Clear();
            Invalidate();
        }

        public string Value
        {
            get { return value; }
            set
            {
                this.value = value ?? "";
                Invalidate();
            }
        }

        public string CurrentText
        {
            get
            {
                int i = values.IndexOf(value);
                return i >= 0 ? texts[i] : "";
            }
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (!Enabled || values.Count == 0) return;
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Renderer = new DarkRenderer();
            menu.ShowImageMargin = false;
            menu.ShowCheckMargin = true;
            menu.Font = Theme.Font(9.5f, false);
            for (int i = 0; i < values.Count; i++)
            {
                ToolStripMenuItem item = new ToolStripMenuItem(texts[i]);
                item.Checked = values[i] == value;
                item.Tag = values[i];
                item.Padding = new Padding(0, Theme.S(3), 0, Theme.S(3));
                item.Click += delegate(object s, EventArgs a)
                {
                    string picked = (string)((ToolStripItem)s).Tag;
                    if (picked == this.value) return;
                    this.value = picked;
                    Invalidate();
                    EventHandler h = Changed;
                    if (h != null) h(this, EventArgs.Empty);
                };
                menu.Items.Add(item);
            }
            menu.MinimumSize = new Size(Width, 0);
            menu.Closed += delegate
            {
                BeginInvoke((MethodInvoker)delegate { menu.Dispose(); });
            };
            menu.Show(this, new Point(0, Height + Theme.S(2)));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Theme.Smooth(g);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            float radius = Theme.F(Compact ? 8 : 10);
            Theme.FillRound(g, Hover && Enabled ? Theme.SurfaceHover : Theme.Surface, r, radius);
            Theme.DrawRound(g, Theme.Border, r, radius, 1f);
            int pad = Theme.S(Compact ? 10 : 14);
            int chevron = Theme.S(8);
            int valueRight = Width - pad - chevron - Theme.S(8);
            if (!string.IsNullOrEmpty(Label))
            {
                Theme.DrawText(g, Label, Theme.Font(9.5f, false), new Rectangle(pad, 0, Width / 2 - pad, Height), Theme.Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
                Theme.DrawText(g, CurrentText, Theme.Font(9.5f, true), new Rectangle(Width / 3, 0, valueRight - Width / 3, Height), Enabled ? Theme.Text : Theme.Faint, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }
            else
            {
                Theme.DrawText(g, CurrentText, Theme.Font(9.25f, false), new Rectangle(pad, 0, valueRight - pad, Height), Enabled ? Theme.Text : Theme.Faint, TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }
            float cx = Width - pad - chevron / 2f;
            float cy = Height / 2f;
            using (Pen p = new Pen(Theme.Muted, Theme.F(1.6f)))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                g.DrawLines(p, new PointF[] { new PointF(cx - chevron / 2f, cy - chevron / 4f), new PointF(cx, cy + chevron / 4f), new PointF(cx + chevron / 2f, cy - chevron / 4f) });
            }
        }
    }

    internal sealed class InputBox : Canvas
    {
        public readonly TextBox Box = new TextBox();

        public InputBox()
        {
            Height = Theme.S(36);
            Box.BorderStyle = BorderStyle.None;
            Box.BackColor = Theme.Surface;
            Box.ForeColor = Theme.Text;
            Box.Font = Theme.Font(9.75f, false);
            Box.GotFocus += delegate { Invalidate(); };
            Box.LostFocus += delegate { Invalidate(); };
            Controls.Add(Box);
            Cursor = Cursors.IBeam;
        }

        public override string Text
        {
            get { return Box.Text; }
            set { Box.Text = value; }
        }

        protected override void OnClick(EventArgs e)
        {
            Box.Focus();
            base.OnClick(e);
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            int h = Box.PreferredHeight;
            Box.SetBounds(Theme.S(10), (Height - h) / 2, Width - Theme.S(20), h);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Theme.Smooth(g);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Theme.FillRound(g, Theme.Surface, r, Theme.F(8));
            Theme.DrawRound(g, Box.Focused ? Theme.Accent : Theme.Border, r, Theme.F(8), 1f);
        }
    }
}
