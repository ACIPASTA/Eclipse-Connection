using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Text;
using System.Windows.Forms;

namespace EclipseConnection
{
    internal static class Sizes
    {
        static readonly string[] Units = { "B", "KB", "MB", "GB", "TB" };

        public static string Bytes(double value)
        {
            double v = Math.Max(0, value);
            int i = 0;
            while (v >= 1000 && i < Units.Length - 1)
            {
                v /= 1024;
                i++;
            }
            return v.ToString(i > 0 && v < 10 ? "0.0" : "0", Lang.Culture) + " " + Units[i];
        }

        public static string Rate(double value)
        {
            return value < 0 ? "—" : Lang.F("traf.rate", Bytes(value));
        }

        public static string Pair(double down, double up, bool rate)
        {
            return "↓ " + (rate ? Rate(down) : Bytes(down)) + "  ↑ " + (rate ? Rate(up) : Bytes(up));
        }
    }

    internal static class LinkText
    {
        public static string State(AppLink link)
        {
            return Lang.T("traf.state." + link.State.ToString().ToLowerInvariant());
        }

        public static Color ColorOf(AppLink link)
        {
            return link.State == LinkState.Open || link.State == LinkState.Datagram ? Theme.Good : link.State == LinkState.Opening ? Theme.Accent : Theme.Faint;
        }

        public static string Protocol(AppLink link)
        {
            return link.Flow.Udp ? "UDP" : "TCP";
        }

        public static string Remote(AppLink link)
        {
            if (!link.Flow.HasRemote) return Lang.F("traf.port", link.Flow.LocalPort);
            string ip = link.Flow.Remote.ToString();
            return (link.Flow.V6 ? "[" + ip + "]" : ip) + ":" + link.Flow.RemotePort.ToString(CultureInfo.InvariantCulture);
        }
    }

    internal sealed class AppList : FlowCanvas
    {
        List<AppTraffic> apps = new List<AppTraffic>();
        bool measured;
        int connections;
        string empty = "";
        int hover = -1;

        public event Action<AppTraffic> Picked;

        public void Show(List<AppTraffic> next, TrafficSnapshot s, string none)
        {
            if (Hover && hover >= 0) next = Steady(next);
            apps = next;
            measured = s != null && s.Measured;
            connections = s == null ? 0 : s.Live;
            empty = none;
            if (hover >= apps.Count) hover = -1;
            Invalidate();
        }

        List<AppTraffic> Steady(List<AppTraffic> next)
        {
            List<AppTraffic> left = new List<AppTraffic>(next);
            List<AppTraffic> list = new List<AppTraffic>();
            foreach (AppTraffic old in apps)
            {
                AppTraffic same = left.Find(delegate(AppTraffic a) { return a.Key == old.Key; });
                if (same == null) continue;
                list.Add(same);
                left.Remove(same);
            }
            list.AddRange(left);
            return list;
        }

        static int RowHeight
        {
            get { return Theme.S(60); }
        }

        public override int HeightFor(int width)
        {
            return Math.Max(Theme.S(60), apps.Count * RowHeight);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int i = e.Y / RowHeight;
            if (i >= apps.Count) i = -1;
            if (i != hover)
            {
                hover = i;
                Cursor = i >= 0 ? Cursors.Hand : Cursors.Default;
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
            base.OnMouseClick(e);
            int i = e.Y / RowHeight;
            Action<AppTraffic> h = Picked;
            if (e.Button == MouseButtons.Left && i >= 0 && i < apps.Count && h != null) h(apps[i]);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Theme.Smooth(g);
            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
            int left = Theme.S(6);
            if (apps.Count == 0)
            {
                Theme.DrawText(g, empty, Theme.Font(8.75f, false), new Rectangle(left, 0, Width - left * 2, Height), Theme.Faint, flags | TextFormatFlags.HorizontalCenter);
                return;
            }
            Font bold = Theme.Font(9.25f, true);
            Font small = Theme.Font(8.25f, false);
            Font tag = Theme.Font(7f, true);
            for (int i = 0; i < apps.Count; i++)
            {
                int y = i * RowHeight;
                if (y > e.ClipRectangle.Bottom || y + RowHeight < e.ClipRectangle.Top) continue;
                AppTraffic a = apps[i];
                if (i == hover) Theme.FillRound(g, Theme.Surface, new RectangleF(0, y + 1, Width, RowHeight - 2), Theme.F(8));
                string rate = measured ? Sizes.Pair(a.DownRate, a.UpRate, true) : "";
                int rateWidth = rate.Length > 0 ? Theme.TextWidth(rate, small) : 0;
                int right = Width - left;
                Theme.DrawText(g, rate, small, new Rectangle(right - rateWidth, y + Theme.S(7), rateWidth, Theme.S(20)), a.Rate >= 1 ? Theme.Text : Theme.Faint, flags | TextFormatFlags.Right);
                string badge = a.Odd ? Lang.T("traf.tag.odd") : a.Background ? Lang.T("traf.tag.hidden") : "";
                int badgeWidth = badge.Length > 0 ? Theme.TextWidth(badge, tag) + Theme.S(12) : 0;
                int room = right - rateWidth - left - Theme.S(10) - (badgeWidth > 0 ? badgeWidth + Theme.S(6) : 0);
                int nameWidth = Math.Min(Theme.TextWidth(a.Name, bold), room);
                Theme.DrawText(g, a.Name, bold, new Rectangle(left, y + Theme.S(7), nameWidth, Theme.S(20)), Theme.Text, flags);
                if (badgeWidth > 0)
                {
                    Rectangle pill = new Rectangle(left + nameWidth + Theme.S(6), y + Theme.S(9), badgeWidth, Theme.S(16));
                    Theme.FillRound(g, a.Odd ? Theme.AccentSoft : Theme.SurfaceActive, pill, pill.Height / 2f);
                    Theme.DrawText(g, badge, tag, pill, a.Odd ? Theme.Accent : Theme.Muted, flags | TextFormatFlags.HorizontalCenter);
                }
                string detail = a.File.Length > 0 && a.File != a.Name ? a.File + "  ·  " : "";
                detail += Lang.F("traf.links", a.Live);
                if (a.Waiting > 0) detail += "  ·  " + Lang.F("traf.waiting", a.Waiting);
                if (measured) detail += "  ·  " + Sizes.Pair(a.Down, a.Up, false);
                Theme.DrawText(g, detail, small, new Rectangle(left, y + Theme.S(28), right - left, Theme.S(18)), Theme.Muted, flags);
                if (connections > 0)
                {
                    RectangleF track = new RectangleF(left, y + RowHeight - Theme.F(8), right - left, Theme.F(3));
                    Theme.FillRound(g, Theme.SurfaceActive, track, track.Height / 2);
                    if (a.Live > 0) Theme.FillRound(g, Theme.Accent, new RectangleF(track.X, track.Y, Math.Max(track.Height, track.Width * a.Live / connections), track.Height), track.Height / 2);
                }
            }
        }
    }

    internal sealed class LinkList : FlowCanvas
    {
        List<AppLink> links = new List<AppLink>();
        bool measured;

        public void Show(List<AppLink> next, bool counted)
        {
            links = next;
            measured = counted;
            Invalidate();
        }

        static int RowHeight
        {
            get { return Theme.S(44); }
        }

        public override int HeightFor(int width)
        {
            return Math.Max(1, links.Count) * RowHeight;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
            int left = Theme.S(2);
            if (links.Count == 0)
            {
                Theme.DrawText(g, Lang.T("traf.nolinks"), Theme.Font(8.75f, false), new Rectangle(left, 0, Width, Height), Theme.Faint, flags);
                return;
            }
            Font body = Theme.Font(9f, false);
            Font small = Theme.Font(8.25f, false);
            int side = Theme.S(150);
            for (int i = 0; i < links.Count; i++)
            {
                int y = i * RowHeight;
                if (y > e.ClipRectangle.Bottom || y + RowHeight < e.ClipRectangle.Top) continue;
                AppLink l = links[i];
                Theme.DrawText(g, LinkText.Protocol(l), small, new Rectangle(left, y + Theme.S(4), Theme.S(34), Theme.S(19)), Theme.Faint, flags);
                Theme.DrawText(g, LinkText.Remote(l), body, new Rectangle(left + Theme.S(36), y + Theme.S(4), Width - side - Theme.S(40), Theme.S(19)), Theme.Text, flags);
                Theme.DrawText(g, LinkText.State(l), small, new Rectangle(Width - side - left, y + Theme.S(4), side, Theme.S(19)), LinkText.ColorOf(l), flags | TextFormatFlags.Right);
                string detail = Lang.F("traf.linkdetail", l.Flow.Pid, l.Flow.LocalPort);
                Theme.DrawText(g, detail, small, new Rectangle(left + Theme.S(36), y + Theme.S(22), Width - side - Theme.S(40), Theme.S(17)), Theme.Faint, flags);
                if (measured && l.State != LinkState.Waiting)
                {
                    Theme.DrawText(g, Sizes.Pair(l.Down, l.Up, false), small, new Rectangle(Width - side - left, y + Theme.S(22), side, Theme.S(17)), Theme.Muted, flags | TextFormatFlags.Right);
                }
                using (Pen p = new Pen(Theme.Border)) g.DrawLine(p, left, y + RowHeight - 1, Width - left, y + RowHeight - 1);
            }
        }
    }

    internal sealed class AppTrafficDialog : DarkDialog
    {
        readonly Controller ctl;
        readonly string key;
        readonly TextLabel facts;
        readonly TextLabel amounts;
        readonly TextLabel hint;
        readonly Panel host = new Panel();
        readonly LinkList list = new LinkList();
        readonly EventHandler changed;
        AppTraffic app;

        public AppTrafficDialog(Controller ctl, AppTraffic app) : base(app.Name, 520, 520, Lang.T("dlg.close"))
        {
            this.ctl = ctl;
            this.app = app;
            key = app.Key;
            facts = AddParagraph(Lang.F("traf.facts", app.File.Length > 0 ? app.File : app.Name, app.Path.Length > 0 ? app.Path : Lang.T("traf.nopath"), " "), Theme.Font(8.75f, false), Theme.Muted);
            facts.Height += Theme.S(4);
            amounts = AddLabel("");
            amounts.Font = Theme.Font(9.25f, true);
            hint = AddParagraph(Lang.T(app.Odd ? "traf.odd" : app.Background ? "traf.hidden" : "traf.gone"), Theme.Font(8.75f, false), Theme.Muted);
            FlatButton copy = new FlatButton(Lang.T("dlg.copy"), false);
            copy.Bounds = Cancel.Bounds;
            Cancel.Visible = false;
            Controls.Add(copy);
            copy.Click += delegate { Copy(Table()); };
            if (app.Path.Length > 0)
            {
                FlatButton open = new FlatButton(Lang.T("traf.open"), false);
                open.Width = Theme.S(150);
                open.Location = new Point(Theme.S(20), Ok.Top);
                open.Click += delegate { Reveal(); };
                Controls.Add(open);
            }
            host.AutoScroll = true;
            host.BackColor = Theme.Back;
            host.HandleCreated += delegate { Theme.DarkScroll(host); };
            host.SetBounds(Theme.S(20), Cursor0 + Theme.S(4), ClientSize.Width - Theme.S(40), Ok.Top - Cursor0 - Theme.S(18));
            host.Controls.Add(list);
            Controls.Add(host);
            changed = delegate { Renew(); };
            ctl.TrafficChanged += changed;
            Renew();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) ctl.TrafficChanged -= changed;
            base.Dispose(disposing);
        }

        void Reveal()
        {
            try
            {
                using (Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + app.Path + "\"") { UseShellExecute = true }))
                {
                }
            }
            catch (Exception ex)
            {
                Fail(hint, ex.Message);
            }
        }

        string Table()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(app.Name).Append('\t').Append(app.Path).Append("\r\n");
            foreach (AppLink l in app.Links)
            {
                sb.Append(LinkText.Protocol(l)).Append('\t').Append(l.Flow.Local).Append(':').Append(l.Flow.LocalPort.ToString(CultureInfo.InvariantCulture)).Append('\t');
                sb.Append(LinkText.Remote(l)).Append('\t').Append(LinkText.State(l)).Append("\tPID ").Append(l.Flow.Pid.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
            }
            return sb.ToString();
        }

        void Renew()
        {
            TrafficSnapshot s = ctl.Traffic;
            if (s == null || IsDisposed) return;
            AppTraffic now = s.Apps.Find(delegate(AppTraffic a) { return string.Equals(a.Key, key, StringComparison.OrdinalIgnoreCase); });
            if (now != null) app = now;
            List<string> pids = new List<string>();
            foreach (int pid in app.Pids)
            {
                if (pids.Count < 8) pids.Add(pid.ToString(CultureInfo.InvariantCulture));
            }
            if (app.Pids.Count > pids.Count) pids.Add("…");
            facts.Set(Lang.F("traf.facts", app.File.Length > 0 ? app.File : app.Name, app.Path.Length > 0 ? app.Path : Lang.T("traf.nopath"), string.Join(", ", pids.ToArray())), Theme.Muted);
            amounts.Set(now == null ? Lang.T("traf.gone") : s.Measured ? Sizes.Pair(app.DownRate, app.UpRate, true) + "   ·   " + Lang.F("traf.sofar", Sizes.Pair(app.Down, app.Up, false)) : Lang.T("traf.unmeasured"), now == null ? Theme.Muted : Theme.Text);
            string text = app.Odd ? Lang.T("traf.odd") : app.Background ? Lang.T("traf.hidden") : app.Windows ? Lang.T("traf.windows") : Lang.F("traf.links", app.Live);
            hint.Set(text, app.Odd ? Theme.Accent : Theme.Muted);
            List<AppLink> links = now == null ? new List<AppLink>() : app.Links;
            list.Show(links, s.Measured);
            int width = host.Width;
            int height = list.HeightFor(width);
            if (height > host.Height) width -= SystemInformation.VerticalScrollBarWidth + Theme.S(4);
            list.SetBounds(0, host.AutoScrollPosition.Y, width, height);
        }
    }

    internal sealed class TrafficView : NetView
    {
        const int TickMs = 2000;
        const int SetCue = 0x1501;
        readonly InputBox search = new InputBox();

        readonly Selector filter = new Selector("", true);
        readonly FlatButton refresh = new FlatButton(Lang.T("traf.refresh"), false);
        readonly MetricStrip totals = new MetricStrip(Lang.T("traf.down"), Lang.T("traf.up"), Lang.T("traf.apps"), Lang.T("traf.connections"));
        readonly NoteList notes = new NoteList();
        readonly AppList list = new AppList();
        readonly Timer timer = new Timer();
        readonly EventHandler changed;

        public TrafficView(Controller ctl) : base(ctl)
        {
            foreach (string f in new string[] { "live", "busy", "hidden", "all" }) filter.Add(f, Lang.T("traf.filter." + f));
            filter.Value = "live";
            search.Box.MaxLength = 80;
            search.Box.TextChanged += delegate { Render(); };
            search.Box.HandleCreated += delegate { Win32.SendText(search.Box.Handle, SetCue, new IntPtr(1), Lang.T("traf.search")); };
            filter.Changed += delegate { Render(); };
            refresh.Click += delegate { Ctl.TrafficTick(); };
            Controls.AddRange(new Control[] { search, filter, refresh });
            Use(totals, notes, list);
            list.Picked += delegate(AppTraffic app)
            {
                using (AppTrafficDialog d = new AppTrafficDialog(Ctl, app)) d.ShowDialog(FindForm());
            };
            timer.Interval = TickMs;
            timer.Tick += delegate { Tick(); };
            changed = delegate { Render(); };
            ctl.TrafficChanged += changed;
            Render();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Ctl.TrafficChanged -= changed;
                timer.Dispose();
                Ctl.TrafficStop();
            }
            base.Dispose(disposing);
        }

        protected override int HeaderHeight
        {
            get { return Theme.S(46); }
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (refresh == null) return;
            int w = ClientSize.Width;
            int gap = Theme.S(8);
            int button = Theme.S(74);
            int choice = Theme.S(132);
            refresh.SetBounds(w - button, 0, button, search.Height);
            filter.SetBounds(refresh.Left - gap - choice, 0, choice, search.Height);
            search.SetBounds(0, 0, filter.Left - gap, search.Height);

        }


        bool Watching
        {
            get
            {
                Form f = FindForm();
                return Visible && f != null && f.WindowState != FormWindowState.Minimized;
            }
        }

        void Tick()
        {
            if (Watching) Ctl.TrafficTick();
            else Ctl.TrafficStop();
        }

        public override void Sync()
        {
            if (Visible == timer.Enabled) return;
            timer.Enabled = Visible;
            Tick();
            Render();
        }

        static bool Matches(AppTraffic a, string query)
        {
            if (query.Length == 0) return true;
            if (a.Name.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0 || a.Path.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 || a.File.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            foreach (int pid in a.Pids)
            {
                if (pid.ToString(CultureInfo.InvariantCulture) == query) return true;
            }
            foreach (AppLink l in a.Links)
            {
                if (l.Flow.HasRemote && LinkText.Remote(l).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) return true;
                if (l.Flow.LocalPort.ToString(CultureInfo.InvariantCulture) == query) return true;
            }
            return false;
        }

        static bool Chosen(AppTraffic a, string filter)
        {
            switch (filter)
            {
                case "busy": return a.Rate >= 1;
                case "hidden": return a.Background || a.Odd;
                case "all": return true;
                default: return a.Live > 0 || a.Rate >= 1;
            }
        }

        internal static List<AppTraffic> Pick(List<AppTraffic> apps, string filter, string query)
        {
            return apps.FindAll(delegate(AppTraffic a) { return Chosen(a, filter) && Matches(a, query); });
        }

        void Render()
        {
            if (!Visible) return;
            TrafficSnapshot s = Ctl.Traffic;
            List<Insight> lines = new List<Insight>();
            if (s == null)
            {
                totals.Show("—", "—", "—", "—");
                lines.Add(new Insight(Tone.Quiet, Lang.T("traf.loading")));
                notes.Show(lines);
                list.Show(new List<AppTraffic>(), null, "");
                Arrange();
                return;
            }
            totals.Show(Sizes.Rate(s.DownRate), Sizes.Rate(s.UpRate), s.Active.ToString(Lang.Culture), s.Live.ToString(Lang.Culture));
            if (s.Measured) lines.Add(new Insight(Tone.Good, Lang.F("traf.measured", Spans.Text(s.Seconds), Sizes.Pair(s.Down, s.Up, false))));
            else lines.Add(new Insight(Tone.Warn, Lang.F("traf.notmeasured", TrafficTrace.Reason(s.Error))));
            if (s.Missed) lines.Add(new Insight(Tone.Warn, Lang.T("traf.missed")));
            notes.Show(lines);
            string query = search.Text.Trim();
            list.Show(Pick(s.Apps, filter.Value, query), s, Lang.T(query.Length > 0 ? "traf.nomatch" : "traf.none"));
            Arrange();
        }
    }
}
