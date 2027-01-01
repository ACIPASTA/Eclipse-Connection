using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace EclipseConnection
{
    internal sealed class ScoreCard : Canvas
    {
        static readonly string[] Parts = { "net.latency", "net.jitter", "net.loss", "net.steady", "net.cuts" };
        static readonly double[] Most = { Quality.LatencyPoints, Quality.JitterPoints, Quality.LossPoints, Quality.SteadyPoints, 10 };
        MonitorView view = new MonitorView();

        public ScoreCard()
        {
            Height = Theme.S(136);
        }

        public void Show(MonitorView next)
        {
            view = next;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Theme.Smooth(g);
            Theme.FillRound(g, Theme.Surface, new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), Theme.F(10));
            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
            int side = Theme.S(128);
            bool ready = view.Score >= 0;
            Color tone = ready ? Tones.OfScore(view.Score) : Theme.Faint;
            Theme.DrawText(g, Lang.T("net.score"), Theme.Font(8.5f, false), new Rectangle(0, Theme.S(10), side, Theme.S(18)), Theme.Muted, flags | TextFormatFlags.HorizontalCenter);
            Theme.DrawText(g, ready ? view.Score.ToString(Lang.Culture) : "—", Theme.Font(30f, true), new Rectangle(0, Theme.S(28), side, Theme.S(54)), Theme.Text, flags | TextFormatFlags.HorizontalCenter);
            string level = !ready ? Lang.T("lat.wait") : view.Down ? Lang.T("net.level.down") : Tones.NameOfScore(view.Score);
            Font levelFont = Theme.Font(9f, true);
            int width = Theme.TextWidth(level, levelFont);
            float dot = Theme.F(7);
            float start = (side - width - dot - Theme.F(6)) / 2;
            using (SolidBrush b = new SolidBrush(tone)) g.FillEllipse(b, start, Theme.F(94) - dot / 2, dot, dot);
            Theme.DrawText(g, level, levelFont, new Rectangle((int)(start + dot + Theme.F(6)), Theme.S(84), width + Theme.S(4), Theme.S(20)), Theme.Text, flags);
            string span = ready ? Lang.F("net.window", Math.Max(1, (int)Math.Round(view.Minutes))) : "";
            Theme.DrawText(g, span, Theme.Font(8f, false), new Rectangle(0, Theme.S(106), side, Theme.S(18)), Theme.Faint, flags | TextFormatFlags.HorizontalCenter);
            double[] lost = { view.Quality.Latency, view.Quality.Jitter, view.Quality.Loss, view.Quality.Steady, view.Quality.Cuts };
            Font small = Theme.Font(8.5f, false);
            int x = side + Theme.S(6);
            int right = Width - Theme.S(14);
            int number = Theme.S(40);
            int label = Theme.S(92);
            for (int i = 0; i < Parts.Length; i++)
            {
                int y = Theme.S(12) + i * Theme.S(23);
                Theme.DrawText(g, Lang.T(Parts[i]), small, new Rectangle(x, y, label, Theme.S(20)), Theme.Muted, flags);
                RectangleF track = new RectangleF(x + label + Theme.S(6), y + Theme.F(8), right - number - x - label - Theme.S(10), Theme.F(5));
                Theme.FillRound(g, Theme.Border, track, track.Height / 2);
                float part = (float)Math.Max(0, 1 - lost[i] / Most[i]);
                if (ready && part > 0.01f) Theme.FillRound(g, part > 0.7f ? Theme.Good : part > 0.35f ? Theme.Accent : Theme.Bad, new RectangleF(track.X, track.Y, Math.Max(track.Height, track.Width * part), track.Height), track.Height / 2);
                string text = !ready ? "—" : lost[i] < 0.5 ? "0" : "−" + Math.Round(lost[i]).ToString("0", Lang.Culture);
                Theme.DrawText(g, text, Theme.Font(8.5f, true), new Rectangle(right - number, y, number, Theme.S(20)), ready && lost[i] >= 0.5 ? Theme.Text : Theme.Faint, flags | TextFormatFlags.Right);
            }
        }
    }

    internal sealed class TargetList : FlowCanvas
    {
        TargetView[] items = new TargetView[0];

        public void Show(TargetView[] next)
        {
            items = next;
            Invalidate();
        }

        static int RowHeight
        {
            get { return Theme.S(46); }
        }

        public override int HeightFor(int width)
        {
            return items.Length * RowHeight;
        }

        static string State(TargetView t, out Color color)
        {
            color = Theme.Muted;
            if (t.Target.Host.Length == 0) return "—";
            if (t.Stats.Sent == 0) return Lang.T(t.Last == LatencyProbe.None ? "net.noname" : "lat.wait");
            if (t.Stats.Replies == 0 || (t.Last < 0 && t.Stats.Loss >= 50))
            {
                color = t.Silent ? Theme.Muted : Theme.Bad;
                return Lang.T("lat.none");
            }
            color = Theme.Text;
            return Spans.Ms(t.Stats.Avg);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
            int y = 0;
            int left = Theme.S(4);
            int side = Theme.S(118);
            foreach (TargetView t in items)
            {
                Color color;
                string state = State(t, out color);
                Theme.DrawText(g, t.Target.Name, Theme.Font(9.5f, false), new Rectangle(left, y + Theme.S(5), Width - side - left * 2, Theme.S(19)), Theme.Text, flags);
                Theme.DrawText(g, t.Target.Host.Length > 0 ? t.Target.Host : Lang.T("net.nogateway"), Theme.Font(8.25f, false), new Rectangle(left, y + Theme.S(23), Width - side - left * 2, Theme.S(17)), Theme.Faint, flags);
                Theme.DrawText(g, state, Theme.Font(9.5f, true), new Rectangle(Width - side - left, y + Theme.S(5), side, Theme.S(19)), color, flags | TextFormatFlags.Right);
                if (t.Stats.Replies > 0)
                {
                    Theme.DrawText(g, Lang.F("lat.detail", Math.Round(t.Stats.Jitter), Spans.Percent(t.Stats.Loss)), Theme.Font(8.25f, false), new Rectangle(Width - side - left, y + Theme.S(23), side, Theme.S(17)),
                        t.Stats.Lost > 1 ? Theme.Accent : Theme.Faint, flags | TextFormatFlags.Right);
                }
                y += RowHeight;
                using (Pen p = new Pen(Theme.Border)) g.DrawLine(p, left, y - 1, Width - left, y - 1);
            }
        }
    }

    internal sealed class StatusView : NetView
    {
        readonly ScoreCard score = new ScoreCard();
        readonly MetricStrip metrics = new MetricStrip(Lang.T("net.latency"), Lang.T("net.jitter"), Lang.T("net.loss"), "DNS");
        readonly TimeChart chart = new TimeChart(Lang.T("net.latency"), false, Theme.Accent);
        readonly NoteList notes = new NoteList();
        readonly SectionLabel targetTitle = new SectionLabel(Lang.T("net.targets"));
        readonly TargetList targets = new TargetList();
        readonly FlatButton edit = new FlatButton(Lang.T("net.edit"), false);
        readonly TextLabel offTitle = new TextLabel(Lang.T("net.off"), Theme.Font(13f, true), Theme.Text);
        readonly NoteList offText = new NoteList();
        readonly FlatButton turnOn = new FlatButton(Lang.T("net.turnon"), true);
        readonly EventHandler changed;

        public StatusView(Controller ctl) : base(ctl)
        {
            offText.Show(new List<Insight> { new Insight(Tone.Quiet, Lang.T("net.off.text")) });
            offTitle.Height = Theme.S(34);
            Use(offTitle, offText, turnOn, score, notes, metrics, chart, targetTitle, targets, edit);
            turnOn.Click += delegate { Ctl.SetMonitor(true); };
            edit.Click += delegate { MonitorDialog.Edit(Ctl, FindForm()); };
            changed = delegate { Sync(); };
            ctl.MonitorChanged += changed;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) Ctl.MonitorChanged -= changed;
            base.Dispose(disposing);
        }

        static int SlotsFor(int seconds)
        {
            return NetTracker.WindowMinutes * 60 / Math.Max(1, seconds);
        }

        ChartData Live(MonitorView v)
        {
            ChartData d = new ChartData();
            int n = v.Samples.Length;
            d.Values = new double[n];
            d.Lost = new bool[n];
            d.Names = new string[n];
            for (int i = 0; i < n; i++)
            {
                d.Lost[i] = v.Samples[i] < 0;
                d.Values[i] = v.Samples[i] < 0 ? double.NaN : v.Samples[i];
                d.Names[i] = v.Times[i].ToLocalTime().ToString("HH:mm:ss", CultureInfo.InvariantCulture);
            }
            d.MinTop = 20;
            d.Slots = Math.Max(2, Math.Max(n, SlotsFor(Ctl.Config.MonitorSeconds)));
            d.Format = Spans.Ms;
            d.Summary = v.Reference.Length > 0 && v.Line.Min >= 0 ? Lang.F("net.range", MonitorTarget.NameOf(v.Reference), v.Line.Min, v.Line.Max) : "";
            d.Ticks.Add(new ChartTick(0, Lang.F("net.ago", NetTracker.WindowMinutes)));
            d.Ticks.Add(new ChartTick(0.5f, Lang.F("net.ago", NetTracker.WindowMinutes / 2)));
            d.Ticks.Add(new ChartTick(1, Lang.T("net.now")));
            return d;
        }

        public override void Sync()
        {
            if (!Visible) return;
            MonitorView v = Ctl.Monitor.View();
            bool on = Ctl.Config.Monitor;
            foreach (Control c in new Control[] { offTitle, offText, turnOn }) Reveal(c, !on);
            foreach (Control c in new Control[] { score, notes, metrics, chart, targetTitle, targets, edit }) Reveal(c, on);
            if (on)
            {
                score.Show(v);
                List<Insight> list = Insights.From(v, DateTime.UtcNow);
                if (v.Ready && !v.Recording) list.Add(new Insight(Tone.Quiet, Lang.T("net.notsaved")));
                notes.Show(list);
                string dns = v.DnsFailing ? Lang.T("lat.none") : v.Dns >= 0 ? v.Dns + " ms" : "—";
                metrics.Show(Spans.Ms(v.Line.Avg), v.Line.Avg < 0 ? "—" : Spans.Ms(v.Line.Jitter), v.Line.Sent == 0 ? "—" : Spans.Percent(v.Line.Loss), dns);
                chart.Show(Live(v));
                targets.Show(v.Targets);
            }
            Arrange();
        }
    }

    internal sealed class MonitorDialog : DarkDialog
    {
        readonly InputBox external = new InputBox();
        readonly InputBox own = new InputBox();
        readonly Selector seconds = new Selector(Lang.T("mon.interval"), false);
        readonly Selector days = new Selector(Lang.T("mon.keep"), false);
        readonly TextLabel status;
        string externalHost = "";
        string ownHost = "";

        MonitorDialog(AppConfig cfg) : base(Lang.T("mon.title"), 420, 440, Lang.T("dlg.save"))
        {
            AddParagraph(Lang.T("mon.intro"), Theme.Font(8.75f, false), Theme.Muted);
            AddLabel(Lang.T("mon.external"));
            AddField(external, 0);
            AddLabel(Lang.T("mon.own"));
            AddField(own, 0);
            foreach (int s in MonitorSettings.SecondChoices) seconds.Add(s.ToString(CultureInfo.InvariantCulture), Lang.F("mon.seconds", s));
            foreach (int d in MonitorSettings.DayChoices) days.Add(d.ToString(CultureInfo.InvariantCulture), Lang.F("mon.days", d));
            AddField(seconds, 0);
            AddField(days, 0);
            status = AddLabel("");
            FitHeight();
            external.Text = cfg.MonitorHost;
            own.Text = cfg.MonitorOwn;
            seconds.Value = cfg.MonitorSeconds.ToString(CultureInfo.InvariantCulture);
            days.Value = cfg.HistoryDays.ToString(CultureInfo.InvariantCulture);
        }

        protected override void Accept()
        {
            if (!HostText.Clean(external.Text, out externalHost))
            {
                Fail(status, Lang.F("mon.bad", external.Text.Trim()));
                return;
            }
            if (!HostText.Clean(own.Text, out ownHost))
            {
                Fail(status, Lang.F("mon.bad", own.Text.Trim()));
                return;
            }
            base.Accept();
        }

        public static void Edit(Controller ctl, IWin32Window owner)
        {
            using (MonitorDialog d = new MonitorDialog(ctl.Config))
            {
                if (d.ShowDialog(owner) != DialogResult.OK) return;
                ctl.Config.MonitorHost = d.externalHost;
                ctl.Config.MonitorOwn = d.ownHost;
                ctl.Config.MonitorSeconds = int.Parse(d.seconds.Value, CultureInfo.InvariantCulture);
                ctl.Config.HistoryDays = int.Parse(d.days.Value, CultureInfo.InvariantCulture);
                ctl.Save(false);
            }
        }
    }
}
