using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace EclipseConnection
{
    internal enum SiteLevel
    {
        Soft,
        Full,
        Wide,
        Raw
    }

    internal sealed class SiteMemory
    {
        public const int Mild = 1;
        public const int Strong = 2;
        const int Capacity = 4096;
        const int LifeSeconds = 6 * 3600;
        const int FreshLimit = 2;
        const int ProvenLimit = 6;

        sealed class Entry
        {
            public SiteLevel Level;
            public bool Proven;
            public int Weight;
            public long Stamp;
        }

        readonly Dictionary<string, Entry> map = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
        readonly object gate = new object();
        bool gentle;
        bool wide;

        static long Now()
        {
            return Stopwatch.GetTimestamp() / Stopwatch.Frequency;
        }

        static SiteLevel First(bool wanted)
        {
            return wanted ? SiteLevel.Full : SiteLevel.Soft;
        }

        internal static SiteLevel Next(SiteLevel level, bool wanted, bool reached, bool gentle, bool wide)
        {
            if (level == SiteLevel.Raw) return SiteLevel.Soft;
            if (level == SiteLevel.Soft && gentle) return reached && !wanted ? SiteLevel.Raw : SiteLevel.Full;
            if (level != SiteLevel.Wide && wide && !reached) return SiteLevel.Wide;
            if (!wanted) return SiteLevel.Raw;
            return gentle ? SiteLevel.Soft : SiteLevel.Full;
        }

        static SiteLevel Current(Entry e, bool wanted)
        {
            return e == null || (wanted && e.Level == SiteLevel.Raw) ? First(wanted) : e.Level;
        }

        Entry Find(string site)
        {
            Entry e;
            if (!map.TryGetValue(site, out e)) return null;
            if (Now() - e.Stamp <= LifeSeconds) return e;
            map.Remove(site);
            return null;
        }

        Entry Add(string site, SiteLevel level)
        {
            if (map.Count >= Capacity) Trim();
            Entry e = new Entry();
            e.Level = level;
            e.Stamp = Now();
            map[site] = e;
            return e;
        }

        void Trim()
        {
            List<KeyValuePair<string, Entry>> all = new List<KeyValuePair<string, Entry>>(map);
            all.Sort(delegate(KeyValuePair<string, Entry> x, KeyValuePair<string, Entry> y) { return x.Value.Stamp.CompareTo(y.Value.Stamp); });
            for (int i = 0; i < Capacity / 4; i++) map.Remove(all[i].Key);
        }

        public SiteLevel Level(string site, bool wanted)
        {
            lock (gate) return Current(Find(site), wanted);
        }

        public void Good(string site, SiteLevel level, bool wanted)
        {
            lock (gate)
            {
                Entry e = Find(site) ?? Add(site, level);
                if (e.Level != level)
                {
                    if (e.Proven) return;
                    e.Level = level;
                }
                e.Proven = true;
                e.Weight = 0;
                e.Stamp = Now();
            }
        }

        public void Bad(string site, SiteLevel level, int weight, bool wanted, bool reached)
        {
            lock (gate)
            {
                Entry e = Find(site) ?? Add(site, First(wanted));
                if (Current(e, wanted) != level) return;
                e.Stamp = Now();
                e.Weight += weight;
                if (e.Weight < (e.Proven ? ProvenLimit : FreshLimit)) return;
                e.Level = Next(level, wanted, reached, gentle, wide);
                e.Proven = false;
                e.Weight = 0;
            }
        }

        public void Reset(bool gentle, bool wide)
        {
            lock (gate)
            {
                this.gentle = gentle;
                this.wide = wide;
                map.Clear();
            }
        }

        public void Clear()
        {
            lock (gate) map.Clear();
        }
    }
}
