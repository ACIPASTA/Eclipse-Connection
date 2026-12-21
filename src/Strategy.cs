using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace EclipseConnection
{
    internal static class Fool
    {
        public const int Ttl = 1;
        public const int AutoTtl = 2;
        public const int BadSum = 4;
        public const int BadSeq = 8;
    }

    internal sealed class Strategy
    {
        public const int SniMiddle = -1;
        public const int SniStart = -2;

        public readonly string Id;
        public readonly int Fooling;
        public readonly int FakeTtl;
        public readonly int Repeat;
        public readonly int[] Splits;
        public readonly bool Disorder;
        readonly CustomStrategy custom;

        public Strategy(string id, int fooling, int fakeTtl, int repeat, int[] splits, bool disorder)
            : this(id, fooling, fakeTtl, repeat, splits, disorder, null)
        {
        }

        Strategy(string id, int fooling, int fakeTtl, int repeat, int[] splits, bool disorder, CustomStrategy custom)
        {
            Id = id;
            Fooling = fooling;
            FakeTtl = Math.Max(0, Math.Min(64, fakeTtl));
            Repeat = Math.Max(1, Math.Min(5, repeat));
            Splits = splits ?? new int[0];
            Disorder = disorder;
            this.custom = custom;
        }

        public string Name
        {
            get { return Lang.T("st." + Id); }
        }

        public string Summary
        {
            get { return custom != null ? custom.Describe() : Lang.T("st." + Id + ".d"); }
        }

        public bool UsesAutoTtl
        {
            get { return (Fooling & Fool.AutoTtl) != 0; }
        }

        public static readonly Strategy[] Builtin = new Strategy[]
        {
            new Strategy("eclipse", Fool.AutoTtl, 5, 1, new int[] { 2, SniMiddle }, true),
            new Strategy("classic", Fool.Ttl, 5, 1, new int[] { 2 }, true),
            new Strategy("auto", Fool.AutoTtl, 0, 1, new int[] { 2 }, true),
            new Strategy("deep", Fool.BadSeq | Fool.BadSum, 0, 1, new int[] { 2 }, true),
            new Strategy("ttl3", Fool.Ttl, 3, 1, new int[0], false),
            new Strategy("split", 0, 0, 1, new int[] { SniMiddle }, false),
            new Strategy("disorder", 0, 0, 1, new int[] { 1, SniMiddle }, true)
        };

        public static Strategy FromCustom(CustomStrategy c)
        {
            if (c == null) c = new CustomStrategy();
            return new Strategy("custom", c.Fooling, c.FakeTtl, c.Repeat, ParseSplits(c.Splits), c.Disorder, c);
        }

        public static bool Known(string id)
        {
            if (string.Equals(id, "custom", StringComparison.OrdinalIgnoreCase)) return true;
            foreach (Strategy s in Builtin)
            {
                if (string.Equals(s.Id, id, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        public static Strategy Find(string id, AppConfig cfg)
        {
            if (string.Equals(id, "custom", StringComparison.OrdinalIgnoreCase)) return FromCustom(cfg != null ? cfg.Custom : null);
            foreach (Strategy s in Builtin)
            {
                if (string.Equals(s.Id, id, StringComparison.OrdinalIgnoreCase)) return s;
            }
            return Builtin[0];
        }

        public static List<Strategy> All(AppConfig cfg)
        {
            List<Strategy> list = new List<Strategy>(Builtin);
            list.Add(FromCustom(cfg != null ? cfg.Custom : null));
            return list;
        }

        public static int[] ParseSplits(string spec)
        {
            List<int> list = new List<int>();
            if (string.IsNullOrEmpty(spec)) return list.ToArray();
            foreach (string raw in spec.Split(new char[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string t = raw.Trim().ToLowerInvariant();
                int v;
                if (t == "sni") v = SniMiddle;
                else if (t == "host") v = SniStart;
                else if (!int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) || v < 1 || v > 1400) continue;
                if (!list.Contains(v)) list.Add(v);
                if (list.Count >= 8) break;
            }
            return list.ToArray();
        }

        public static string FormatSplits(int[] splits)
        {
            StringBuilder sb = new StringBuilder();
            foreach (int v in splits)
            {
                if (sb.Length > 0) sb.Append(',');
                if (v == SniMiddle) sb.Append("sni");
                else if (v == SniStart) sb.Append("host");
                else sb.Append(v.ToString(CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }
    }

    internal sealed class Isp
    {
        public readonly string Id;
        public readonly string[] Order;

        Isp(string id, params string[] order)
        {
            Id = id;
            Order = order;
        }

        public string Name
        {
            get { return Lang.T("isp." + Id); }
        }

        public static readonly Isp[] All = new Isp[]
        {
            new Isp("other", "eclipse", "classic", "auto", "ttl3", "deep", "split", "disorder"),
            new Isp("ttnet", "classic", "eclipse", "auto", "ttl3", "deep", "split", "disorder"),
            new Isp("superonline", "auto", "deep", "ttl3", "eclipse", "classic", "split", "disorder"),
            new Isp("vodafone", "classic", "eclipse", "deep", "auto", "split", "disorder", "ttl3"),
            new Isp("turknet", "eclipse", "split", "disorder", "classic", "auto", "deep", "ttl3"),
            new Isp("kablonet", "eclipse", "classic", "auto", "deep", "split", "disorder", "ttl3"),
            new Isp("reseller", "classic", "eclipse", "auto", "ttl3", "deep", "split", "disorder"),
            new Isp("mobile", "eclipse", "deep", "classic", "auto", "split", "disorder", "ttl3")
        };

        public static Isp Find(string id)
        {
            foreach (Isp i in All)
            {
                if (string.Equals(i.Id, id, StringComparison.OrdinalIgnoreCase)) return i;
            }
            return All[0];
        }

        public string Recommended
        {
            get { return Order[0]; }
        }

        public List<Strategy> Ordered(AppConfig cfg)
        {
            List<Strategy> list = new List<Strategy>();
            foreach (string id in Order) list.Add(Strategy.Find(id, cfg));
            list.Add(Strategy.FromCustom(cfg != null ? cfg.Custom : null));
            return list;
        }
    }
}
