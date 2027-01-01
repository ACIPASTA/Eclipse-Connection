using System;
using System.Collections.Generic;
using System.Globalization;

namespace EclipseConnection
{
    internal enum Tone
    {
        Bad,
        Warn,
        Good,
        Quiet
    }

    internal sealed class Insight
    {
        public readonly Tone Tone;
        public readonly string Text;

        public Insight(Tone tone, string text)
        {
            Tone = tone;
            Text = text;
        }
    }

    internal static class Spans
    {
        public static string Text(double seconds)
        {
            long s = (long)Math.Max(0, Math.Round(seconds));
            if (s < 60) return Lang.F("span.sec", s);
            long m = (s + 30) / 60;
            if (m < 60) return Lang.F("span.min", m);
            long h = m / 60;
            if (h < 48) return m % 60 == 0 ? Lang.F("span.hour", h) : Lang.F("span.hourmin", h, m % 60);
            return Lang.F("span.day", h / 24);
        }

        public static string Percent(double value)
        {
            double v = Math.Max(0, value);
            string text = v == 0 ? "0" : v < 0.1 ? 0.1.ToString("0.0", Lang.Culture) : v.ToString(v < 10 ? "0.0" : "0", Lang.Culture);
            return Lang.F("fmt.percent", v > 0 && v < 0.1 ? "<" : "", text);
        }

        public static string Ms(double value)
        {
            return value < 0 ? "—" : Math.Round(value).ToString("0", Lang.Culture) + " ms";
        }
    }

    internal static class EventText
    {
        static string Base(NetEvent e)
        {
            return e.Kind.EndsWith(NetEvent.End, StringComparison.Ordinal) ? e.Kind.Substring(0, e.Kind.Length - NetEvent.End.Length) : e.Kind;
        }

        static bool Ended(NetEvent e)
        {
            return e.Kind.EndsWith(NetEvent.End, StringComparison.Ordinal);
        }

        public static bool Known(NetEvent e)
        {
            return Lang.Has("tl." + Base(e));
        }

        public static Tone ToneOf(NetEvent e)
        {
            if (Ended(e) || e.Kind == NetEvent.Back) return Tone.Good;
            if (e.Kind == NetEvent.Paused) return Tone.Quiet;
            return e.Kind == NetEvent.Lost || e.Kind == NetEvent.Dns || e.Kind == NetEvent.Target ? Tone.Bad : Tone.Warn;
        }

        static string NameFor(NetEvent e, string kind)
        {
            return kind == NetEvent.Target || kind == NetEvent.TargetSlow ? MonitorTarget.NameOf(e.Arg(0)) : "";
        }

        public static string Title(NetEvent e)
        {
            string kind = Base(e);
            return Lang.F((Ended(e) ? "tl.over." : "tl.") + kind, NameFor(e, kind));
        }

        internal static string Place(string place)
        {
            return place == "local" || place == "outside" ? " " + Lang.T("ins.place." + place) : "";
        }

        internal static string Value(double value, string usual)
        {
            double normal;
            string text = Spans.Ms(value);
            return double.TryParse(usual, NumberStyles.Float, CultureInfo.InvariantCulture, out normal) ? text + " " + Lang.F("ins.usual", Spans.Ms(normal)) : text;
        }

        public static string Detail(NetEvent e)
        {
            string kind = Base(e);
            if (Ended(e)) return Lang.F("tl.lasted", Spans.Text(e.Number(NameFor(e, kind).Length > 0 ? 1 : 0)));
            switch (kind)
            {
                case NetEvent.Lost:
                    return Lang.T(e.Arg(0).Length > 0 && Lang.Has("ins.down." + e.Arg(0)) ? "ins.down." + e.Arg(0) : "ins.down.any");
                case NetEvent.Back:
                    return Lang.F("tl.back.text", Spans.Text(e.Number(0)));
                case NetEvent.Paused:
                    return Lang.F("tl.paused.text", Spans.Text(e.Number(0)));
                case NetEvent.Latency:
                    return Lang.F("tl.latency.text", Value(e.Number(0), e.Arg(1))) + Place(e.Arg(2));
                case NetEvent.Loss:
                    return Lang.F("tl.loss.text", Spans.Percent(e.Number(0))) + Place(e.Arg(1));
                case NetEvent.Dns:
                    return Lang.T("ins.dns");
                case NetEvent.DnsSlow:
                    return Lang.F("tl.dnsslow.text", Value(e.Number(0), e.Arg(1)));
                case NetEvent.Target:
                    return Lang.T("tl.target.text");
                case NetEvent.TargetSlow:
                    return Lang.F("tl.targetslow.text", Spans.Ms(e.Number(1)), Spans.Ms(e.Number(2)));
                case NetEvent.Unstable:
                    return e.Number(1) >= 3 ? Lang.F("ins.cuts", e.Arg(1)) : Lang.F("tl.unstable.text", Spans.Ms(e.Number(0)));
            }
            return "";
        }

    }

    internal static class Insights
    {
        static string Since(NetEvent e, DateTime now)
        {
            return Spans.Text(Math.Max(60, (now - e.Time).TotalSeconds));
        }

        public static string Hour(int hour)
        {
            return new DateTime(2000, 1, 1, hour, 0, 0).ToString("HH:mm", CultureInfo.InvariantCulture);
        }

        public static List<Insight> From(MonitorView v, DateTime now)
        {
            List<Insight> list = new List<Insight>();
            if (v.Down)
            {
                string key = "ins.down." + v.Place;
                list.Add(new Insight(Tone.Bad, Lang.F("ins.down", Spans.Text((now - v.DownSince).TotalSeconds)) + " " + Lang.T(v.Place.Length > 0 && Lang.Has(key) ? key : "ins.down.any")));
                return list;
            }
            if (!v.Ready)
            {
                list.Add(new Insight(Tone.Quiet, Lang.T("ins.wait")));
                return list;
            }
            bool lineFine = true;
            NetEvent e;
            if (v.Active.TryGetValue(NetEvent.Latency, out e))
            {
                lineFine = false;
                list.Add(new Insight(Tone.Warn, Lang.F("ins.latency", Since(e, now), EventText.Value(e.Number(0), e.Arg(1))) + EventText.Place(e.Arg(2))));
            }
            if (v.Active.TryGetValue(NetEvent.Loss, out e))
            {
                lineFine = false;
                list.Add(new Insight(Tone.Warn, Lang.F("ins.loss", Spans.Percent(e.Number(0))) + EventText.Place(e.Arg(1))));
            }
            if (v.Active.TryGetValue(NetEvent.Unstable, out e))
            {
                lineFine = false;
                list.Add(new Insight(Tone.Warn, e.Number(1) >= 3 ? Lang.F("ins.cuts", e.Arg(1)) : Lang.F("ins.unstable", Spans.Ms(e.Number(0)))));
            }
            if (v.Active.ContainsKey(NetEvent.Dns)) list.Add(new Insight(Tone.Bad, Lang.T("ins.dns")));
            else if (v.Active.TryGetValue(NetEvent.DnsSlow, out e)) list.Add(new Insight(Tone.Warn, Lang.F("ins.dnsslow", EventText.Value(e.Number(0), e.Arg(1)))));
            foreach (TargetView t in v.Targets)
            {
                if (!t.Target.Chosen) continue;
                string id = " " + t.Target.Id;
                if (v.Active.ContainsKey(NetEvent.Target + id))
                {
                    list.Add(new Insight(Tone.Bad, Lang.F(lineFine ? "ins.target" : "ins.target.also", t.Target.Name)));
                }
                else if (v.Active.TryGetValue(NetEvent.TargetSlow + id, out e))
                {
                    list.Add(new Insight(Tone.Warn, Lang.F("ins.targetslow", t.Target.Name, Spans.Ms(e.Number(1)), Spans.Ms(e.Number(2)))));
                }
                else if (t.Silent && v.Minutes >= 1)
                {
                    list.Add(new Insight(Tone.Quiet, Lang.F("ins.silent", t.Target.Name)));
                }
            }
            if (lineFine)
            {
                int level = Quality.Level(v.Score);
                string key = level == 3 ? "ins.good" : level == 2 ? "ins.fine" : "ins.weak";
                list.Insert(0, new Insight(level >= 2 ? Tone.Good : Tone.Warn, Lang.F(key, Spans.Ms(v.Line.Avg), Spans.Percent(v.Line.Loss))));
            }
            if (v.Pattern != null)
            {
                list.Add(new Insight(Tone.Warn, Lang.F("ins.pattern", v.Pattern.BadDays, v.Pattern.Days, Hour(v.Pattern.From), Hour(v.Pattern.To))));
            }
            if (v.Usual.Avg < 0) list.Add(new Insight(Tone.Quiet, Lang.T("ins.learn")));
            return list;
        }
    }
}
