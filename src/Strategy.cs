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
        public readonly string Name;
        public readonly string Summary;
        public readonly int Fooling;
        public readonly int FakeTtl;
        public readonly int Repeat;
        public readonly int[] Splits;
        public readonly bool Disorder;

        public Strategy(string id, string name, string summary, int fooling, int fakeTtl, int repeat, int[] splits, bool disorder)
        {
            Id = id;
            Name = name;
            Summary = summary;
            Fooling = fooling;
            FakeTtl = Math.Max(0, Math.Min(64, fakeTtl));
            Repeat = Math.Max(1, Math.Min(5, repeat));
            Splits = splits ?? new int[0];
            Disorder = disorder;
        }

        public bool UsesAutoTtl
        {
            get { return (Fooling & Fool.AutoTtl) != 0; }
        }

        public static readonly Strategy[] Builtin = new Strategy[]
        {
            new Strategy("eclipse", "Eclipse Uyarlamalı", "Sunucu mesafesine göre sahte paket, SNI ortasından bölme ve ters sıra", Fool.AutoTtl, 5, 1, new int[] { 2, SniMiddle }, true),
            new Strategy("classic", "Klasik TTL 5", "TTL 5 sahte paket, 2. bayttan bölme ve ters sıra", Fool.Ttl, 5, 1, new int[] { 2 }, true),
            new Strategy("auto", "Otomatik TTL", "Yalnızca güvenli mesafede sahte paket, 2. bayttan ters bölme", Fool.AutoTtl, 0, 1, new int[] { 2 }, true),
            new Strategy("deep", "Derin Karıştırma", "Bozuk sağlama ve geçmiş sıra numaralı sahte paket, ters bölme", Fool.BadSeq | Fool.BadSum, 0, 1, new int[] { 2 }, true),
            new Strategy("ttl3", "Kısa TTL 3", "Yalnızca TTL 3 sahte paket, bölme yok", Fool.Ttl, 3, 1, new int[0], false),
            new Strategy("split", "Hafif Bölme", "Sahte paket yok, SNI ortasından tek bölme", 0, 0, 1, new int[] { SniMiddle }, false),
            new Strategy("disorder", "Ters Sıra", "Sahte paket yok, çoklu bölme ve ters sıra", 0, 0, 1, new int[] { 1, SniMiddle }, true)
        };

        public static Strategy FromCustom(CustomStrategy c)
        {
            if (c == null) c = new CustomStrategy();
            return new Strategy("custom", "Özel", c.Describe(), c.Fooling, c.FakeTtl, c.Repeat, ParseSplits(c.Splits), c.Disorder);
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
        public readonly string Name;
        public readonly string[] Order;

        Isp(string id, string name, params string[] order)
        {
            Id = id;
            Name = name;
            Order = order;
        }

        public static readonly Isp[] All = new Isp[]
        {
            new Isp("other", "Bilmiyorum / Diğer", "eclipse", "classic", "auto", "ttl3", "deep", "split", "disorder"),
            new Isp("ttnet", "Türk Telekom", "classic", "eclipse", "auto", "ttl3", "deep", "split", "disorder"),
            new Isp("superonline", "Turkcell Superonline", "auto", "deep", "ttl3", "eclipse", "classic", "split", "disorder"),
            new Isp("vodafone", "Vodafone Net", "classic", "eclipse", "deep", "auto", "split", "disorder", "ttl3"),
            new Isp("turknet", "TurkNet", "eclipse", "split", "disorder", "classic", "auto", "deep", "ttl3"),
            new Isp("kablonet", "Kablonet / Türksat", "eclipse", "classic", "auto", "deep", "split", "disorder", "ttl3"),
            new Isp("reseller", "Millenicom, D-Smart ve diğer altyapılar", "classic", "eclipse", "auto", "ttl3", "deep", "split", "disorder"),
            new Isp("mobile", "Mobil hat veya modem", "eclipse", "deep", "classic", "auto", "split", "disorder", "ttl3")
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
