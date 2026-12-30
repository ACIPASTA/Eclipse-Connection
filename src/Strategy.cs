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
        public const int Md5 = 16;
        public const int NoAck = 32;
        public const int All = 63;
        public const int Standalone = BadSum | BadSeq | Md5 | NoAck;
    }

    internal sealed class Strategy
    {
        public const int SniMiddle = -1;
        public const int SniStart = -2;
        public const int SniEnd = -3;

        public readonly string Id;
        public readonly int Fooling;
        public readonly int FakeTtl;
        public readonly int Repeat;
        public readonly int[] Splits;
        public readonly bool Disorder;
        public readonly bool Mirror;
        public readonly bool Overlap;
        public readonly bool Wrap;
        public readonly bool Mask;
        readonly CustomStrategy custom;

        public Strategy(string id, int fooling, int fakeTtl, int repeat, int[] splits, bool disorder)
            : this(id, fooling, fakeTtl, repeat, splits, disorder, false, false, false, false, null)
        {
        }

        public Strategy(string id, int fooling, int fakeTtl, int repeat, int[] splits, bool disorder, bool mirror, bool overlap, bool wrap, bool mask = false)
            : this(id, fooling, fakeTtl, repeat, splits, disorder, mirror, overlap, wrap, mask, null)
        {
        }

        Strategy(string id, int fooling, int fakeTtl, int repeat, int[] splits, bool disorder, bool mirror, bool overlap, bool wrap, bool mask, CustomStrategy custom)
        {
            Id = id;
            Fooling = fooling;
            FakeTtl = Math.Max(0, Math.Min(64, fakeTtl));
            Repeat = Math.Max(1, Math.Min(5, repeat));
            Splits = splits ?? new int[0];
            Disorder = disorder && !overlap;
            Mirror = mirror;
            Overlap = overlap;
            Wrap = wrap;
            Mask = mask && !overlap && !wrap;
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

        public Strategy Under(int hop)
        {
            if (hop <= 0 || custom != null || UsesAutoTtl || FakeTtl <= hop + 1) return this;
            return new Strategy(Id, Fooling, hop + 1, Repeat, Splits, Disorder, Mirror, Overlap, Wrap, Mask, null);
        }

        public static readonly Strategy Raw = new Strategy("raw", 0, 0, 1, null, false);
        public static readonly Strategy Cut = new Strategy("split", 0, 0, 1, new int[] { SniMiddle }, false);
        public static readonly Strategy Swap = new Strategy("disorder", 0, 0, 1, new int[] { SniMiddle }, true);
        static readonly Strategy[] low = BuildLow();

        static Strategy[] BuildLow()
        {
            Strategy[] list = new Strategy[Soft.LastHop + 2];
            list[0] = Raw;
            for (int i = 1; i < list.Length; i++) list[i] = new Strategy("low", Fool.Ttl, i, 1, null, false);
            return list;
        }

        public static Strategy Low(int ttl)
        {
            return low[Math.Max(0, Math.Min(low.Length - 1, ttl))];
        }

        public static readonly Strategy[] Builtin = new Strategy[]
        {
            new Strategy("eclipse", Fool.AutoTtl, 5, 1, new int[] { 2, SniMiddle }, true),
            new Strategy("classic", Fool.Ttl, 5, 1, new int[] { 2 }, true),
            new Strategy("auto", Fool.AutoTtl, 0, 1, new int[] { 2 }, true),
            new Strategy("deep", Fool.BadSeq | Fool.BadSum, 0, 1, new int[] { 2 }, true),
            new Strategy("ttl3", Fool.Ttl, 3, 1, new int[0], false),
            new Strategy("split", 0, 0, 1, new int[] { SniMiddle }, false),
            new Strategy("disorder", 0, 0, 1, new int[] { 1, SniMiddle }, true),
            new Strategy("mirror", Fool.AutoTtl, 4, 2, new int[] { 1, SniMiddle }, true, true, false, false),
            new Strategy("wrap", Fool.AutoTtl, 4, 1, new int[] { SniMiddle }, false, true, false, true),
            new Strategy("md5", Fool.Md5, 0, 2, new int[] { 2, SniMiddle }, true, true, false, false),
            new Strategy("noack", Fool.NoAck, 0, 2, new int[] { 2, SniMiddle }, true, true, false, false),
            new Strategy("overlap", 0, 0, 1, new int[] { SniMiddle }, false, false, true, false),
            new Strategy("mask", Fool.AutoTtl, 4, 1, new int[] { SniMiddle }, false, false, false, false, true),
            new Strategy("recoil", Fool.AutoTtl, 4, 1, new int[] { SniMiddle }, true, true, false, true)
        };

        public static Strategy FromCustom(CustomStrategy c)
        {
            if (c == null) c = new CustomStrategy();
            return new Strategy("custom", c.Fooling, c.FakeTtl, c.Repeat, ParseSplits(c.Splits), c.Disorder, c.Mirror, c.Overlap, c.Wrap, c.Mask, c);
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
                else if (t == "end") v = SniEnd;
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
                else if (v == SniEnd) sb.Append("end");
                else sb.Append(v.ToString(CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }
    }

    internal static class Soft
    {
        public const string Unknown = "";
        public const string Split = "split";
        public const string Reverse = "reverse";
        public const string Full = "full";
        public const string Open = "open";
        public const int FirstHop = 2;
        public const int LastHop = 10;

        public static string Clean(string value)
        {
            string v = (value ?? "").Trim().ToLowerInvariant();
            return v == Full || Passes(v) ? v : Unknown;
        }

        public static int Hop(string value)
        {
            int n;
            return int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out n) && n >= FirstHop && n <= LastHop ? n : 0;
        }

        public static bool Passes(string value)
        {
            return value == Split || value == Reverse || value == Open || Hop(value) > 0;
        }

        public static string Describe(string value)
        {
            if (Hop(value) > 0) return Lang.F("soft.hop", value);
            if (value == Split || value == Reverse) return Lang.T("soft.cut");
            return Lang.T(value == Full ? "soft.full" : value == Open ? "soft.open" : "soft.unknown");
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
            new Isp("other", "eclipse", "classic", "mirror", "auto", "md5", "wrap", "mask", "ttl3", "deep", "recoil", "split", "disorder", "overlap", "noack"),
            new Isp("ttnet", "classic", "eclipse", "mirror", "auto", "md5", "wrap", "mask", "ttl3", "deep", "recoil", "split", "disorder", "overlap", "noack"),
            new Isp("superonline", "auto", "mirror", "deep", "md5", "ttl3", "wrap", "mask", "recoil", "eclipse", "classic", "split", "disorder", "overlap", "noack"),
            new Isp("vodafone", "classic", "eclipse", "mirror", "md5", "deep", "auto", "wrap", "mask", "recoil", "split", "disorder", "overlap", "noack", "ttl3"),
            new Isp("turknet", "eclipse", "split", "mirror", "disorder", "classic", "md5", "wrap", "mask", "auto", "recoil", "overlap", "deep", "noack", "ttl3"),
            new Isp("kablonet", "eclipse", "classic", "mirror", "auto", "md5", "wrap", "mask", "deep", "recoil", "split", "disorder", "overlap", "noack", "ttl3"),
            new Isp("reseller", "classic", "eclipse", "mirror", "auto", "md5", "wrap", "mask", "ttl3", "deep", "recoil", "split", "disorder", "overlap", "noack"),
            new Isp("mobile", "eclipse", "mirror", "deep", "md5", "classic", "auto", "wrap", "mask", "recoil", "split", "disorder", "overlap", "noack", "ttl3")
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
