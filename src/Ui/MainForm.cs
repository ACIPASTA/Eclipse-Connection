using System;
using System.Drawing;
using System.Windows.Forms;

namespace EclipseConnection
{
    internal sealed class HeaderBar : Canvas
    {
        readonly Bitmap mark;
        int state;

        public HeaderBar()
        {
            Height = Theme.S(66);
            mark = IconArt.Render(Theme.S(30), true);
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

        protected override void Dispose(bool disposing)
        {
            if (disposing) mark.Dispose();
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Theme.Smooth(g);
            int pad = Theme.S(22);
            g.DrawImage(mark, pad, (Height - mark.Height) / 2, mark.Width, mark.Height);
            int tx = pad + mark.Width + Theme.S(12);
            string label = Lang.T(state == 1 ? "head.on" : state == 2 ? "head.wait" : "head.off");
            Color fore = state == 1 ? Theme.Good : state == 2 ? Theme.Accent : Theme.Muted;
            Color back = state == 1 ? Theme.GoodSoft : state == 2 ? Theme.AccentSoft : Theme.Surface;
            Font pillFont = Theme.Font(8.5f, true);
            int dot = Theme.S(7);
            int h = Theme.S(26);
            int w = Theme.TextWidth(label, pillFont) + dot + Theme.S(28);
            RectangleF pill = new RectangleF(Width - pad - w - 0.5f, (Height - h) / 2f, w, h);
            int textRight = (int)pill.X - Theme.S(8);
            Theme.DrawText(g, "Eclipse Connection", Theme.Font(11.5f, true), new Rectangle(tx, Theme.S(14), textRight - tx, Theme.S(22)), Theme.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            Theme.DrawText(g, Lang.T("head.tagline"), Theme.Font(8.5f, false), new Rectangle(tx, Theme.S(36), textRight - tx, Theme.S(18)), Theme.Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            Theme.FillRound(g, back, pill, h / 2f);
            if (state == 0) Theme.DrawRound(g, Theme.Border, pill, h / 2f, 1f);
            using (SolidBrush b = new SolidBrush(fore))
            {
                g.FillEllipse(b, pill.X + Theme.S(12), pill.Y + (h - dot) / 2f, dot, dot);
            }
            Rectangle text = new Rectangle((int)pill.X + Theme.S(12) + dot + Theme.S(6), (int)pill.Y, w - dot - Theme.S(18), h);
            Theme.DrawText(g, label, pillFont, text, fore, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    internal sealed class MainForm : Form
    {
        readonly Controller ctl;
        readonly HeaderBar header = new HeaderBar();
        readonly NavBar nav = new NavBar(Lang.T("nav.home"), Lang.T("nav.methods"), Lang.T("nav.apps"), Lang.T("nav.speed"), Lang.T("nav.network"), Lang.T("nav.settings"));
        readonly Panel content = new Panel();
        readonly PageBase[] pages;
        readonly Icon appIcon;
        readonly EventHandler changed;

        public MainForm(Controller ctl, int page)
        {
            this.ctl = ctl;
            SuspendLayout();
            Text = "Eclipse Connection";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            KeyPreview = true;
            BackColor = Theme.Back;
            ForeColor = Theme.Text;
            Font = Theme.Font(9.5f, false);
            ClientSize = new Size(Theme.S(420), Theme.S(640));
            appIcon = IconArt.AppIcon();
            Icon = appIcon;
            header.Dock = DockStyle.Top;
            nav.Dock = DockStyle.Top;
            content.Dock = DockStyle.Fill;
            content.BackColor = Theme.Back;
            content.Padding = new Padding(Theme.S(22), Theme.S(16), Theme.S(22), Theme.S(18));
            HomePage home = new HomePage(ctl);
            home.OpenStrategies += delegate { nav.Selected = 1; };
            pages = new PageBase[] { home, new StrategyPage(ctl), new AppsPage(ctl), new SpeedPage(ctl), new NetworkPage(ctl), new SettingsPage(ctl) };
            for (int i = 0; i < pages.Length; i++)
            {
                pages[i].Visible = i == 0;
                content.Controls.Add(pages[i]);
            }
            nav.SelectedChanged += delegate { ShowPage(nav.Selected); };
            Controls.Add(content);
            Controls.Add(nav);
            Controls.Add(header);
            ResumeLayout(false);
            changed = delegate { Sync(); };
            ctl.Changed += changed;
            Sync();
            if (page > 0) ShowPage(page);
        }

        public int Page
        {
            get { return nav.Selected; }
        }

        public void ShowPage(int index)
        {
            if (index < 0 || index >= pages.Length) return;
            if (nav.Selected != index)
            {
                nav.Selected = index;
                return;
            }
            content.SuspendLayout();
            for (int i = 0; i < pages.Length; i++) pages[i].Visible = i == index;
            content.ResumeLayout(true);
        }

        void Sync()
        {
            if (IsDisposed) return;
            header.State = ctl.Busy || ctl.Status.Healing ? 2 : ctl.Status.Running ? 1 : 0;
            foreach (PageBase p in pages) p.Sync();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Win32.DarkFrame(Handle, Theme.Back);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Control && e.KeyCode >= Keys.D1 && e.KeyCode < Keys.D1 + pages.Length)
            {
                ShowPage(e.KeyCode - Keys.D1);
                e.Handled = true;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) ctl.Changed -= changed;
            base.Dispose(disposing);
            if (disposing) appIcon.Dispose();
        }
    }
}
