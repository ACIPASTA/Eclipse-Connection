using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace EclipseConnection
{
    internal sealed class DayTable : FlowCanvas
    {
        List<HistoryBucket> days = new List<HistoryBucket>();
        int hover = -1;

        public event Action<DateTime> Picked;

        public void Show(List<HistoryBucket> next)
        {
            days = next;
            hover = -1;
            Invalidate();
        }

        static int RowHeight
        {
            get { return Theme.S(32); }
        }

        static int HeadHeight
        {
            get { return Theme.S(24); }
        }

        public override int HeightFor(int width)
        {
            return days.Count == 0 ? 0 : HeadHeight + days.Count * RowHeight;
        }

        int IndexAt(int y)
        {
            int i = y < HeadHeight ? -1 : (y - HeadHeight) / RowHeight;
            return i < days.Count ? i : -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int i = IndexAt(e.Y);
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
            int i = IndexAt(e.Y);
            Action<DateTime> h = Picked;
            if (e.Button == MouseButtons.Left && i >= 0 && h != null) h(days[i].From.ToLocalTime().Date);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Theme.Smooth(g);
            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
            int left = Theme.S(4);
            int first = Theme.S(92);
            string[] heads = { Lang.T("net.latency"), Lang.T("net.jitter.short"), Lang.T("net.loss.short"), Lang.T("net.cuts.short"), Lang.T("net.score.short") };
            int w = (Width - first - left * 2) / heads.Length;
            Font small = Theme.Font(7.75f, false);
            for (int i = 0; i < heads.Length; i++) Theme.DrawText(g, heads[i], small, new Rectangle(first + w * i, 0, w, HeadHeight), Theme.Faint, flags | TextFormatFlags.Right);
            Font body = Theme.Font(8.75f, false);
            for (int d = 0; d < days.Count; d++)
            {
                HistoryBucket b = days[d];
                int y = HeadHeight + d * RowHeight;
                if (d == hover) Theme.FillRound(g, Theme.Surface, new RectangleF(0, y, Width, RowHeight - 1), Theme.F(6));
                Theme.DrawText(g, b.From.ToLocalTime().ToString("ddd d MMM", Lang.Culture), body, new Rectangle(left, y, first - left, RowHeight), Theme.Text, flags);
                string[] cells =
                {
                    Spans.Ms(b.Avg), b.Avg < 0 ? "—" : Spans.Ms(b.Jitter), b.Sent == 0 ? "—" : Spans.Percent(b.Loss),
                    b.Cuts.ToString(Lang.Culture), Math.Round(b.Score).ToString("0", Lang.Culture)
                };
                for (int i = 0; i < cells.Length; i++)
                {
                    bool last = i == cells.Length - 1;
                    Rectangle r = new Rectangle(first + w * i, y, w, RowHeight);
                    Theme.DrawText(g, cells[i], last ? Theme.Font(8.75f, true) : body, r, last ? Theme.Text : Theme.Muted, flags | TextFormatFlags.Right);
                    if (last) Mark(g, Tones.OfScore(b.Score), r.Right - Theme.TextWidth(cells[i], Theme.Font(8.75f, true)) - Theme.F(13), y + RowHeight / 2f);
                }
                using (Pen p = new Pen(Theme.Border)) g.DrawLine(p, left, y + RowHeight - 1, Width - left, y + RowHeight - 1);
            }
        }
    }

    internal sealed class Timeline : FlowCanvas
    {
        const int Limit = 80;
        readonly List<NetEvent> events = new List<NetEvent>();
        int hidden;

        public void Show(List<NetEvent> all)
        {
            events.Clear();
            hidden = 0;
            for (int i = all.Count - 1; i >= 0; i--)
            {
                if (!EventText.Known(all[i])) continue;
                if (events.Count < Limit) events.Add(all[i]);
                else hidden++;
            }
            Invalidate();
        }

        static Font Body
        {
            get { return Theme.Font(8.5f, false); }
        }

        static int Indent
        {
            get { return Theme.S(62); }
        }

        static DateTime DayOf(NetEvent e)
        {
            return e.Time.ToLocalTime().Date;
        }

        static int RowHeight(NetEvent e, int width)
        {
            return Theme.S(22) + TextHeight(EventText.Detail(e), Body, width - Indent - Theme.S(4)) + Theme.S(10);
        }

        public override int HeightFor(int width)
        {
            if (events.Count == 0) return Theme.S(34);
            int h = hidden > 0 ? Theme.S(26) : 0;
            DateTime day = DateTime.MinValue;
            foreach (NetEvent e in events)
            {
                if (DayOf(e) != day) h += Theme.S(26);
                day = DayOf(e);
                h += RowHeight(e, width);
            }
            return h;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Theme.Smooth(g);
            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
            int left = Theme.S(4);
            if (events.Count == 0)
            {
                Theme.DrawText(g, Lang.T("hist.noevents"), Theme.Font(8.75f, false), new Rectangle(left, 0, Width - left, Height), Theme.Faint, flags);
                return;
            }
            int y = 0;
            DateTime day = DateTime.MinValue;
            foreach (NetEvent v in events)
            {
                if (DayOf(v) != day)
                {
                    day = DayOf(v);
                    Theme.DrawText(g, day.ToString(Lang.Current == "tr" ? "d MMMM dddd" : "dddd, d MMMM", Lang.Culture), Theme.Font(8.5f, true), new Rectangle(left, y + Theme.S(4), Width - left, Theme.S(20)), Theme.Muted, flags);
                    y += Theme.S(26);
                }
                int h = RowHeight(v, Width);
                if (y + h >= e.ClipRectangle.Top && y <= e.ClipRectangle.Bottom)
                {
                    using (Pen p = new Pen(Theme.Border)) g.DrawLine(p, Theme.F(52), y, Theme.F(52), y + h);
                    Theme.DrawText(g, v.Time.ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture), Body, new Rectangle(left, y, Theme.S(40), Theme.S(22)), Theme.Faint, flags);
                    Mark(g, Tones.Of(EventText.ToneOf(v)), Theme.F(52) - Theme.F(3.5f), y + Theme.F(11));
                    Theme.DrawText(g, EventText.Title(v), Theme.Font(9f, true), new Rectangle(Indent, y, Width - Indent - left, Theme.S(22)), Theme.Text, flags);
                    Theme.DrawText(g, EventText.Detail(v), Body, new Rectangle(Indent, y + Theme.S(22), Width - Indent - left, h - Theme.S(22)), Theme.Muted, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak);
                }
                y += h;
            }
            if (hidden > 0) Theme.DrawText(g, Lang.F("hist.more", hidden), Body, new Rectangle(left, y, Width - left, Theme.S(26)), Theme.Faint, flags);
        }
    }

    internal sealed class RangeDialog : DarkDialog
    {
        readonly InputBox from = new InputBox();
        readonly InputBox to = new InputBox();
        readonly TextLabel status;
        public DateTime First;
        public DateTime Last;

        public RangeDialog(DateTime first, DateTime last) : base(Lang.T("range.title"), 340, 260, Lang.T("range.show"))
        {
            AddLabel(Lang.T("range.from"));
            AddField(from, 0);
            AddLabel(Lang.T("range.to"));
            AddField(to, 0);
            status = AddLabel(Lang.F("range.hint", Write(DateTime.Today)));
            FitHeight();
            from.Text = Write(first);
            to.Text = Write(last);
        }

        static string Write(DateTime d)
        {
            return d.ToString("d", Lang.Culture);
        }

        internal static bool Read(string text, out DateTime day)
        {
            string s = (text ?? "").Trim();
            string[] forms = { "yyyy-MM-dd", "d.M.yyyy", "dd.MM.yyyy" };
            if (!DateTime.TryParseExact(s, forms, CultureInfo.InvariantCulture, DateTimeStyles.None, out day) && !DateTime.TryParse(s, Lang.Culture, DateTimeStyles.None, out day)) return false;
            day = day.Date;
            return day.Year >= 2000 && day.Year < 2200;
        }

        protected override void Accept()
        {
            if (!Read(from.Text, out First) || !Read(to.Text, out Last))
            {
                Fail(status, Lang.F("range.hint", Write(DateTime.Today)));
                return;
            }
            if (Last > DateTime.Today) Last = DateTime.Today;
            if (First > Last || (Last - First).TotalDays >= MonitorSettings.DayChoices[MonitorSettings.DayChoices.Length - 1])
            {
                Fail(status, Lang.T(First > Last ? "range.order" : "range.long"));
                return;
            }
            base.Accept();
        }
    }

    internal sealed class HistoryView : NetView
    {
        readonly Selector range = new Selector("", true);
        readonly FlatButton back = new FlatButton("‹", false);
        readonly FlatButton next = new FlatButton("›", false);
        readonly TextLabel period = new TextLabel("", Theme.Font(9.25f, true), Theme.Text);
        readonly MetricStrip summary = new MetricStrip(Lang.T("net.score"), Lang.T("net.latency"), Lang.T("net.loss"), Lang.T("net.cuts.short"));
        readonly NoteList notes = new NoteList();
        readonly TimeChart score = new TimeChart(Lang.T("net.score"), false, Theme.Accent);
        readonly TimeChart latency = new TimeChart(Lang.T("hist.latency"), false, Theme.Accent);
        readonly TimeChart jitter = new TimeChart(Lang.T("net.jitter"), false, Theme.Accent);
        readonly TimeChart loss = new TimeChart(Lang.T("net.loss"), true, Theme.Accent);
        readonly TimeChart dns = new TimeChart(Lang.T("hist.dns"), false, Theme.Accent);
        readonly TimeChart cuts = new TimeChart(Lang.T("net.cuts"), true, Theme.Bad);
        readonly SectionLabel daysTitle = new SectionLabel(Lang.T("hist.days"));
        readonly DayTable table = new DayTable();
        readonly SectionLabel eventsTitle = new SectionLabel(Lang.T("hist.events"));
        readonly Timeline timeline = new Timeline();
        readonly NoteList kept = new NoteList();
        readonly FlatButton clear = new FlatButton(Lang.T("hist.clear"), false);
        readonly EventHandler changed;
        DateTime first = DateTime.Today;
        DateTime last = DateTime.Today;
        string mode = "day";
        int request;
        bool loading;
        bool filled;
        DateTime loaded = DateTime.MinValue;

        public HistoryView(Controller ctl) : base(ctl)
        {
            foreach (string m in new string[] { "day", "week", "month", "custom" }) range.Add(m, Lang.T("hist." + m));
            range.Value = mode;
            range.Height = Theme.S(34);
            period.Flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
            back.Font = Theme.Font(12f, true);
            next.Font = Theme.Font(12f, true);
            Controls.AddRange(new Control[] { range, back, next, period });
            Reveal(kept, false);
            Reveal(clear, false);
            Use(notes, summary, score, latency, jitter, loss, dns, cuts, daysTitle, table, eventsTitle, timeline, kept, clear);
            range.Changed += delegate { Choose(range.Value); };
            back.Click += delegate { Shift(-1); };
            next.Click += delegate { Shift(1); };
            table.Picked += delegate(DateTime day)
            {
                mode = "day";
                range.Value = mode;
                first = day;
                last = day;
                Load();
            };
            clear.Click += delegate { Clear(); };
            changed = delegate { Renew(); };
            ctl.MonitorChanged += changed;
            Outline(null);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) Ctl.MonitorChanged -= changed;
            base.Dispose(disposing);
        }

        protected override int HeaderHeight
        {
            get { return Theme.S(44); }
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (range == null) return;
            int arrow = Theme.S(32);
            int w = ClientSize.Width;
            range.SetBounds(0, 0, Theme.S(118), range.Height);
            back.SetBounds(range.Right + Theme.S(8), 0, arrow, range.Height);
            next.SetBounds(w - arrow, 0, arrow, range.Height);
            period.SetBounds(back.Right + Theme.S(4), 0, next.Left - back.Right - Theme.S(8), range.Height);
        }

        int Span
        {
            get { return (int)Math.Round((last - first).TotalDays) + 1; }
        }

        void Choose(string value)
        {
            if (value == "custom")
            {
                using (RangeDialog d = new RangeDialog(first, last))
                {
                    if (d.ShowDialog(FindForm()) != DialogResult.OK)
                    {
                        range.Value = mode;
                        return;
                    }
                    first = d.First;
                    last = d.Last;
                }
            }
            else
            {
                last = last > DateTime.Today ? DateTime.Today : last;
                if (mode == "day" && last != DateTime.Today && value != "day") last = last.AddDays(value == "week" ? 3 : 14);
                if (last > DateTime.Today) last = DateTime.Today;
                first = last.AddDays(value == "week" ? -6 : value == "month" ? -29 : 0);
            }
            mode = value;
            Load();
        }

        void Shift(int direction)
        {
            int days = Span * direction;
            DateTime moved = last.AddDays(days);
            if (moved > DateTime.Today)
            {
                if (last >= DateTime.Today) return;
                days = (int)(DateTime.Today - last).TotalDays;
            }
            first = first.AddDays(days);
            last = last.AddDays(days);
            Load();
        }

        string PeriodText()
        {
            if (Span == 1) return last == DateTime.Today ? Lang.T("hist.today") : last == DateTime.Today.AddDays(-1) ? Lang.T("hist.yesterday") : last.ToString("d MMMM yyyy", Lang.Culture);
            return first.ToString("d MMM", Lang.Culture) + " – " + last.ToString("d MMM", Lang.Culture);
        }

        void Load()
        {
            int id = ++request;
            loading = true;
            loaded = DateTime.UtcNow;
            DateTime from = HistoryMath.Utc(first);
            DateTime to = HistoryMath.Utc(last.AddDays(1));
            DateTime before = HistoryMath.Utc(first.AddDays(-Span));
            period.Set(PeriodText(), Theme.Text);
            next.Enabled = last < DateTime.Today;
            if (!filled) Outline(Lang.T("hist.loading"));
            Ctl.LoadHistory(before, to, delegate(HistorySlice slice, int days, long bytes)
            {
                if (id != request || IsDisposed) return;
                loading = false;
                Fill(slice, from, to, days, bytes);
            });
        }

        void Outline(string text)
        {
            bool empty = text != null || !filled;
            foreach (Control c in new Control[] { summary, score, latency, jitter, loss, dns, cuts, daysTitle, table, eventsTitle, timeline }) Reveal(c, !empty);
            if (text != null) notes.Show(new List<Insight> { new Insight(Tone.Quiet, text) });
            Arrange();
        }

        static ChartData Series(List<HistoryBucket> buckets, Func<HistoryBucket, double> value, Func<double, string> format, double minTop, string caption, List<ChartTick> ticks, bool daily, bool single)
        {
            ChartData d = new ChartData();
            d.Values = new double[buckets.Count];
            d.Names = new string[buckets.Count];
            for (int i = 0; i < buckets.Count; i++)
            {
                HistoryBucket b = buckets[i];
                double v = b.Minutes == 0 ? -1 : value(b);
                d.Values[i] = v < 0 ? double.NaN : v;
                DateTime at = b.From.ToLocalTime();
                d.Names[i] = daily ? at.ToString("ddd d MMM", Lang.Culture) : single ? at.ToString("HH:mm", CultureInfo.InvariantCulture) : at.ToString("ddd HH:mm", Lang.Culture);
            }
            d.Format = format;
            d.MinTop = minTop;
            d.Summary = caption;
            d.Ticks = ticks;
            return d;
        }

        List<ChartTick> Marks(DateTime from, DateTime to)
        {
            List<ChartTick> ticks = new List<ChartTick>();
            double whole = (to - from).TotalMinutes;
            if (Span == 1)
            {
                for (int h = 0; h <= 24; h += 6) ticks.Add(new ChartTick(h / 24f, Insights.Hour(h % 24)));
                return ticks;
            }
            int step = Math.Max(1, (int)Math.Ceiling(Span / 7.0));
            for (int i = 0; i < Span; i += step)
            {
                DateTime day = first.AddDays(i);
                float at = (float)((HistoryMath.Utc(day) - from).TotalMinutes / whole) + 0.5f / Span;
                ticks.Add(new ChartTick(at, day.ToString(Span <= 7 ? "ddd d" : "d MMM", Lang.Culture)));
            }
            return ticks;
        }

        static string Count(double v)
        {
            return Math.Round(v).ToString("0", Lang.Culture);
        }

        void Fill(HistorySlice slice, DateTime from, DateTime to, int days, long bytes)
        {
            List<MinuteRecord> now = slice.Minutes.FindAll(delegate(MinuteRecord m) { return m.Time >= from; });
            List<MinuteRecord> before = slice.Minutes.FindAll(delegate(MinuteRecord m) { return m.Time < from; });
            List<NetEvent> events = slice.Events.FindAll(delegate(NetEvent e) { return e.Time >= from; });
            HistoryBucket total = HistoryMath.Total(now, from, to);
            HistoryBucket past = HistoryMath.Total(before, from, from);
            kept.Show(new List<Insight> { new Insight(Tone.Quiet, Lang.F("hist.kept", days, Sizes.Bytes(bytes), Ctl.Config.HistoryDays) + (slice.Skipped > 0 ? " " + Lang.F("hist.skipped", slice.Skipped) : "")) });
            Reveal(kept, days > 0);
            Reveal(clear, days > 0);
            if (total.Minutes == 0 && events.Count == 0)
            {
                filled = false;
                Outline(Lang.T(Ctl.Config.Monitor ? "hist.empty" : "hist.emptyoff"));
                return;
            }
            filled = true;
            bool daily = Span > 10;
            List<HistoryBucket> parts = daily ? HistoryMath.Days(now, first, last) : HistoryMath.Split(now, from, to, Span == 1 ? 15 : Span <= 3 ? 30 : 120);
            List<ChartTick> ticks = Marks(from, to);
            bool single = Span == 1;
            string average = Lang.F("hist.avg", Count(total.Score));
            ChartData s = Series(parts, delegate(HistoryBucket b) { return b.Score; }, Count, 100, average, ticks, daily, single);
            s.Top = 100;
            score.Show(s);
            ChartData l = Series(parts, delegate(HistoryBucket b) { return b.Avg; }, Spans.Ms, 20, Lang.F("hist.avg", Spans.Ms(total.Avg)), ticks, daily, single);
            l.Low = new double[parts.Count];
            l.High = new double[parts.Count];
            for (int i = 0; i < parts.Count; i++)
            {
                l.Low[i] = parts[i].Avg < 0 ? double.NaN : parts[i].Min;
                l.High[i] = parts[i].Avg < 0 ? double.NaN : parts[i].Max;
            }
            l.Detail = delegate(int i) { return Lang.F("hist.minmax", Spans.Ms(parts[i].Avg), parts[i].Min, parts[i].Max); };
            latency.Show(l);
            jitter.Show(Series(parts, delegate(HistoryBucket b) { return b.Avg < 0 ? -1 : b.Jitter; }, Spans.Ms, 10, Lang.F("hist.avg", total.Avg < 0 ? "—" : Spans.Ms(total.Jitter)), ticks, daily, single));
            loss.Show(Series(parts, delegate(HistoryBucket b) { return b.Sent == 0 ? -1 : b.Loss; }, Spans.Percent, 2, Lang.F("hist.avg", Spans.Percent(total.Loss)), ticks, daily, single));
            dns.Show(Series(parts, delegate(HistoryBucket b) { return b.Dns; }, Spans.Ms, 20, Lang.F("hist.avg", Spans.Ms(total.Dns)), ticks, daily, single));
            double longest = 0;
            foreach (NetEvent e in events)
            {
                if (e.Kind == NetEvent.Back) longest = Math.Max(longest, e.Number(0));
            }
            string outages = total.Cuts == 0 ? Lang.T("hist.nocuts") : Lang.F("hist.cuts", total.Cuts, Spans.Text(total.Offline), Spans.Text(longest));
            cuts.Show(Series(parts, delegate(HistoryBucket b) { return b.Cuts; }, Count, 2, outages, ticks, daily, single));
            summary.Show(Count(total.Score), Spans.Ms(total.Avg), total.Sent == 0 ? "—" : Spans.Percent(total.Loss), total.Cuts.ToString(Lang.Culture));
            notes.Show(Trends(total, past));
            timeline.Show(events);
            List<HistoryBucket> byDay = Span == 1 ? new List<HistoryBucket>() : HistoryMath.Days(now, first, last);
            byDay.RemoveAll(delegate(HistoryBucket b) { return b.Minutes == 0; });
            byDay.Reverse();
            table.Show(byDay);
            Outline(null);
            Reveal(daysTitle, byDay.Count > 0);
            Reveal(table, byDay.Count > 0);
            Arrange();
        }

        internal static List<Insight> Trends(HistoryBucket now, HistoryBucket past)
        {
            const int enough = 30;
            List<Insight> list = new List<Insight>();
            if (now.Score >= 0) list.Add(new Insight(Quality.Level(now.Score) >= 2 ? Tone.Good : Tone.Warn, Lang.F("hist.measured", Tones.NameOfScore(now.Score), Spans.Text(now.Minutes * 60))));
            if (now.Minutes < enough || past.Minutes < enough)
            {
                list.Add(new Insight(Tone.Quiet, Lang.T("hist.nocompare")));
                return list;
            }
            int noted = list.Count;
            if (now.Avg >= 0 && past.Avg >= 0)
            {
                double move = now.Avg - past.Avg;
                if (Math.Abs(move) >= 3 && Math.Abs(move) >= past.Avg * 0.1) list.Add(Trend("latency", move > 0, Spans.Ms(now.Avg), Spans.Ms(past.Avg)));
                move = now.Jitter - past.Jitter;
                if (Math.Abs(move) >= 2 && Math.Abs(move) >= past.Jitter * 0.2) list.Add(Trend("jitter", move > 0, Spans.Ms(now.Jitter), Spans.Ms(past.Jitter)));
            }
            if (now.Sent > 0 && past.Sent > 0 && Math.Abs(now.Loss - past.Loss) >= 0.3) list.Add(Trend("loss", now.Loss > past.Loss, Spans.Percent(now.Loss), Spans.Percent(past.Loss)));
            if (now.Cuts > past.Cuts ? now.Minutes <= past.Minutes * 1.25 : now.Cuts < past.Cuts && now.Minutes >= past.Minutes * 0.8) list.Add(Trend("cuts", now.Cuts > past.Cuts, now.Cuts.ToString(Lang.Culture), past.Cuts.ToString(Lang.Culture)));
            if (list.Count == noted) list.Add(new Insight(Tone.Quiet, Lang.T("hist.same")));
            return list;
        }

        static Insight Trend(string what, bool worse, string now, string past)
        {
            return new Insight(worse ? Tone.Warn : Tone.Good, Lang.F("hist." + what + (worse ? ".up" : ".down"), now, past));
        }

        void Clear()
        {
            using (MessageDialog d = new MessageDialog(Lang.T("hist.clear"), Lang.T("hist.clearask"), Lang.T("hist.clear"), true))
            {
                if (d.ShowDialog(FindForm()) != DialogResult.OK) return;
            }
            Ctl.ClearHistory(delegate(string error)
            {
                if (IsDisposed) return;
                filled = false;
                if (error == null) Load();
                else Outline(Lang.F("err.save", error));
            });
        }

        void Renew()
        {
            if (!Visible || loading || last < DateTime.Today) return;
            if ((DateTime.UtcNow - loaded).TotalSeconds >= (Span <= 2 ? 60 : 600)) Load();
        }

        public override void Sync()
        {
            if (!Visible) return;
            if (loaded == DateTime.MinValue) Load();
            else Renew();
        }
    }
}
