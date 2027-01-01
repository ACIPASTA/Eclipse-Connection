using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace EclipseConnection
{
    internal static class Tones
    {
        public static Color Of(Tone tone)
        {
            return tone == Tone.Bad ? Theme.Bad : tone == Tone.Warn ? Theme.Accent : tone == Tone.Good ? Theme.Good : Theme.Faint;
        }

        public static Color OfScore(double score)
        {
            int level = Quality.Level(score);
            return level >= 2 ? Theme.Good : level == 1 ? Theme.Accent : Theme.Bad;
        }

        public static string NameOfScore(double score)
        {
            return Lang.T("net.level." + Quality.Level(score));
        }
    }

    internal abstract class FlowCanvas : Canvas
    {
        static readonly Graphics Ruler = Graphics.FromImage(new Bitmap(1, 1));

        public abstract int HeightFor(int width);

        protected static int TextHeight(string text, Font font, int width)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            return TextRenderer.MeasureText(Ruler, text, font, new Size(Math.Max(20, width), int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Height;
        }

        protected static void Mark(Graphics g, Color color, float x, float y)
        {
            float d = Theme.F(7);
            using (SolidBrush b = new SolidBrush(color)) g.FillEllipse(b, x, y - d / 2, d, d);
        }
    }

    internal abstract class NetView : PageBase
    {
        protected readonly Panel Host = ScrollHost();
        protected readonly List<Control> Rows = new List<Control>();

        protected NetView(Controller ctl) : base(ctl)
        {
            Controls.Add(Host);
        }

        protected virtual int HeaderHeight
        {
            get { return 0; }
        }

        protected void Use(params Control[] controls)
        {
            Rows.AddRange(controls);
            Host.Controls.AddRange(controls);
        }

        protected List<Control> Shown()
        {
            return Rows.FindAll(delegate(Control c) { return !Hidden.Contains(c); });
        }

        protected readonly HashSet<Control> Hidden = new HashSet<Control>();

        protected void Reveal(Control c, bool visible)
        {
            if (visible) Hidden.Remove(c);
            else Hidden.Add(c);
            c.Visible = visible;
        }

        static int Measure(IList<Control> rows, int width, int gap)
        {
            int total = 0;
            foreach (Control c in rows)
            {
                FlowCanvas f = c as FlowCanvas;
                if (f != null) f.Height = f.HeightFor(width);
                total += c.Height + gap;
            }
            return total;
        }

        protected void Arrange()
        {
            int top = HeaderHeight;
            Host.SetBounds(0, top, ClientSize.Width, Math.Max(1, ClientSize.Height - top));
            List<Control> rows = Shown();
            int gap = Theme.S(8);
            if (Measure(rows, Host.Width, gap) > Host.Height) Measure(rows, Host.Width - SystemInformation.VerticalScrollBarWidth - Theme.S(4), gap);
            Stack(Host, rows, gap);
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            Arrange();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!IsDisposed && !Disposing) Sync();
        }
    }

    internal sealed class NoteList : FlowCanvas
    {
        List<Insight> items = new List<Insight>();

        public void Show(List<Insight> next)
        {
            items = next;
            Invalidate();
        }

        public bool Any
        {
            get { return items.Count > 0; }
        }

        static Font Body
        {
            get { return Theme.Font(9f, false); }
        }

        public override int HeightFor(int width)
        {
            int h = Theme.S(10);
            foreach (Insight i in items) h += TextHeight(i.Text, Body, width - Theme.S(44)) + Theme.S(10);
            return items.Count == 0 ? 0 : h;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            if (items.Count == 0) return;
            Theme.Smooth(g);
            Theme.FillRound(g, Theme.Surface, new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), Theme.F(10));
            int y = Theme.S(10);
            foreach (Insight i in items)
            {
                int h = TextHeight(i.Text, Body, Width - Theme.S(44));
                Mark(g, Tones.Of(i.Tone), Theme.F(14), y + Theme.F(8.5f));
                Theme.DrawText(g, i.Text, Body, new Rectangle(Theme.S(30), y, Width - Theme.S(44), h + Theme.S(2)), i.Tone == Tone.Quiet ? Theme.Muted : Theme.Text, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak);
                y += h + Theme.S(10);
            }
        }
    }

    internal sealed class NetworkPage : PageBase
    {
        readonly Segments tabs = new Segments(Lang.T("net.tab.status"), Lang.T("net.tab.history"), Lang.T("net.tab.traffic"));
        readonly PageBase[] views;

        public NetworkPage(Controller ctl) : base(ctl)
        {
            views = new PageBase[] { new StatusView(ctl), new HistoryView(ctl), new TrafficView(ctl) };
            Controls.Add(tabs);
            for (int i = 0; i < views.Length; i++)
            {
                views[i].Dock = DockStyle.None;
                views[i].Visible = i == 0;
                Controls.Add(views[i]);
            }
            tabs.SelectedChanged += delegate
            {
                for (int i = 0; i < views.Length; i++) views[i].Visible = i == tabs.Selected;
            };
        }

        public int View
        {
            get { return tabs.Selected; }
            set { tabs.Selected = value; }
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (views == null) return;
            tabs.SetBounds(0, 0, ClientSize.Width, tabs.Height);
            int top = tabs.Height + Theme.S(10);
            foreach (PageBase v in views) v.SetBounds(0, top, ClientSize.Width, Math.Max(1, ClientSize.Height - top));
        }

        public override void Sync()
        {
            foreach (PageBase v in views)
            {
                if (v.Visible) v.Sync();
            }
        }
    }
}
