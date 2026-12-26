using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace EclipseConnection
{
    internal sealed class FlowTable
    {
        public const int TimeoutSeconds = 6;
        const int SettleSeconds = 2;
        const int RetryMilliseconds = 200;
        const int Capacity = 2048;
        const uint HelloSpan = 65536;

        sealed class Flow
        {
            public string Site;
            public uint Seq;
            public SiteLevel Level;
            public bool Wanted;
            public bool Answered;
            public bool Raised;
            public bool Suspect;
            public long Stamp;
        }

        readonly Dictionary<string, Flow> map = new Dictionary<string, Flow>(StringComparer.Ordinal);
        readonly SiteMemory sites;
        readonly object gate = new object();
        long lastSweep;
        int failStreak;
        long succeeded;
        long failed;

        public FlowTable(SiteMemory sites)
        {
            this.sites = sites;
        }

        public long Succeeded
        {
            get
            {
                lock (gate) return succeeded;
            }
        }

        public long Failed
        {
            get
            {
                lock (gate) return failed;
            }
        }

        public int FailStreak
        {
            get
            {
                lock (gate)
                {
                    Sweep(Stopwatch.GetTimestamp());
                    return failStreak;
                }
            }
        }

        public void ResetHealth()
        {
            lock (gate)
            {
                map.Clear();
                failStreak = 0;
            }
        }

        static bool Passed(long now, long since, long milliseconds)
        {
            return (now - since) * 1000 >= Stopwatch.Frequency * milliseconds;
        }

        void Fail(Flow f, bool reached)
        {
            if (f.Site == null) return;
            sites.Bad(f.Site, f.Raised ? SiteLevel.Soft : f.Level, SiteMemory.Strong, f.Wanted, reached);
            if (!f.Wanted) return;
            failStreak++;
            failed++;
        }

        void Settle(Flow f)
        {
            if (!f.Raised) sites.Good(f.Site, f.Level, f.Wanted);
            if (f.Wanted) failStreak = 0;
        }

        void Sweep(long now)
        {
            lastSweep = now;
            List<string> done = null;
            foreach (KeyValuePair<string, Flow> kv in map)
            {
                if (!Passed(now, kv.Value.Stamp, (kv.Value.Answered ? SettleSeconds : TimeoutSeconds) * 1000)) continue;
                if (done == null) done = new List<string>();
                done.Add(kv.Key);
            }
            if (done == null) return;
            foreach (string key in done)
            {
                Flow f = map[key];
                map.Remove(key);
                if (f.Answered) Settle(f);
                else Fail(f, false);
            }
        }

        void Add(string key, Flow f, long now)
        {
            if (map.Count >= Capacity || Passed(now, lastSweep, 1000)) Sweep(now);
            if (map.Count >= Capacity) map.Clear();
            f.Stamp = now;
            map[key] = f;
        }

        public void Watch(string key)
        {
            lock (gate) Add(key, new Flow(), Stopwatch.GetTimestamp());
        }

        public SiteLevel Open(string key, uint seq, string site, bool wanted)
        {
            return Open(key, seq, site, wanted, Stopwatch.GetTimestamp());
        }

        internal SiteLevel Open(string key, uint seq, string site, bool wanted, long now)
        {
            lock (gate)
            {
                Flow f;
                if (map.TryGetValue(key, out f) && f.Site != null)
                {
                    if (f.Answered && f.Seq != seq && unchecked(seq - f.Seq) < HelloSpan) return f.Level;
                    if (!f.Answered && f.Seq == seq)
                    {
                        if (f.Level == SiteLevel.Soft && Passed(now, f.Stamp, RetryMilliseconds))
                        {
                            sites.Bad(f.Site, SiteLevel.Soft, SiteMemory.Mild, f.Wanted, false);
                            f.Level = SiteLevel.Full;
                            f.Raised = true;
                        }
                        return f.Level;
                    }
                    if (f.Answered) Settle(f);
                }
                f = new Flow();
                f.Site = site;
                f.Seq = seq;
                f.Wanted = wanted;
                f.Level = sites.Level(site, wanted);
                Add(key, f, now);
                return f.Level;
            }
        }

        public bool Waiting(string key)
        {
            lock (gate)
            {
                Flow f;
                return map.TryGetValue(key, out f) && !f.Answered && !Passed(Stopwatch.GetTimestamp(), f.Stamp, TimeoutSeconds * 1000);
            }
        }

        public bool Suspect(string key)
        {
            lock (gate)
            {
                Flow f;
                if (!map.TryGetValue(key, out f) || f.Answered || f.Suspect) return false;
                f.Suspect = true;
                return true;
            }
        }

        public void Answer(string key)
        {
            lock (gate)
            {
                Flow f;
                if (!map.TryGetValue(key, out f) || f.Answered) return;
                if (f.Site == null)
                {
                    map.Remove(key);
                    return;
                }
                f.Answered = true;
                f.Stamp = Stopwatch.GetTimestamp();
                if (f.Wanted) succeeded++;
            }
        }

        public bool Refuse(string key, bool reached)
        {
            lock (gate)
            {
                Flow f;
                if (!map.TryGetValue(key, out f) || (f.Answered && !reached)) return false;
                map.Remove(key);
                Fail(f, reached);
                return true;
            }
        }

        internal void Expire(long now)
        {
            lock (gate) Sweep(now);
        }
    }
}
