using System;
using System.Globalization;
using System.Net;
using System.Threading;

namespace EclipseConnection
{
    internal sealed class EngineHost
    {
        const int HealThreshold = 3;
        const int TuneHours = 6;
        const int RetryMinutes = 2;
        const int PoolThreads = 32;

        readonly object gate = new object();
        AppConfig cfg;
        Engine engine;
        LanShare lan;
        NetWatch watch;
        Timer health;
        NetInfo network = new NetInfo();
        volatile bool active;
        volatile bool healing;
        volatile bool tuning;
        volatile int generation;
        int checking;
        string near = "";
        DateTime nextTune = DateTime.MinValue;
        DateTime nextHeal = DateTime.MinValue;
        DateTime nextWarn = DateTime.MinValue;
        DateTime nextRetry = DateTime.MinValue;
        string eventText = "";
        long eventId;
        string fault = "";

        public bool Active
        {
            get { return active; }
        }

        public bool Running
        {
            get
            {
                Engine e = engine;
                return active && (healing || (e != null && e.Running));
            }
        }

        public void Start(AppConfig source)
        {
            lock (gate)
            {
                StopLocked(false);
                generation++;
                RaisePool();
                cfg = source.Clone();
                try
                {
                    cfg.Networks = AppConfig.Load().Networks;
                }
                catch (Exception)
                {
                }
                network = NetIdentity.Current();
                if (NetworkProfiles.Apply(cfg, network))
                {
                    Log.Write(Lang.F("log.profile", network.Name, Strategy.Find(cfg.Strategy, cfg).Name));
                    Event("ev.profile");
                }
                Persist();
                StartEngineLocked();
                active = true;
                fault = "";
                nextHeal = DateTime.UtcNow.AddSeconds(45);
                StartLanLocked();
                watch = new NetWatch(OnNetworkChanged);
                health = new Timer(Check, null, 2000, 5000);
                Log.Write(Lang.F("log.on", engine.Active.Name, engine.TargetCount));
            }
        }

        static void RaisePool()
        {
            int workers;
            int ports;
            ThreadPool.GetMinThreads(out workers, out ports);
            ThreadPool.SetMinThreads(Math.Max(workers, PoolThreads), Math.Max(ports, PoolThreads));
        }

        public void Stop(bool log)
        {
            lock (gate)
            {
                StopLocked(log);
            }
        }

        void StopLocked(bool log)
        {
            generation++;
            bool was = active;
            active = false;
            healing = false;
            tuning = false;
            if (health != null)
            {
                health.Dispose();
                health = null;
            }
            if (watch != null)
            {
                watch.Dispose();
                watch = null;
            }
            if (lan != null)
            {
                lan.Dispose();
                lan = null;
            }
            if (engine != null)
            {
                engine.Stop();
                engine = null;
            }
            if (was && log) Log.Write(Lang.T("log.off"));
        }

        void StartEngineLocked()
        {
            Engine e = new Engine(cfg, false);
            e.SetNear(near);
            e.Start();
            engine = e;
            nextTune = DateTime.UtcNow;
        }

        void StartLanLocked()
        {
            bool share = cfg.LanShare;
            AppConfig snapshot = cfg;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    if (share) Firewall.Ensure();
                    else if (Firewall.Present()) Firewall.Remove();
                }
                catch (Exception)
                {
                }
            });
            if (!share) return;
            lan = new LanShare(snapshot, AllowSelf);
            lan.SetNear(near);
            lan.Start();
        }

        void AllowSelf(IPAddress ip)
        {
            Engine e = engine;
            if (e != null) e.AllowSelf(ip);
        }

        void Persist()
        {
            AppConfig state = cfg;
            try
            {
                AppConfig.Update(delegate(AppConfig disk) { NetworkProfiles.CopyState(state, disk); });
            }
            catch (Exception ex)
            {
                Log.Write(Lang.F("log.configwrite", ex.Message));
            }
        }

        void Event(string key)
        {
            string net = (network.Name ?? "").Replace('|', ' ').Replace('\n', ' ').Replace('\r', ' ');
            eventText = key + "|" + (cfg != null ? cfg.Strategy : "") + "|" + net;
            eventId = DateTime.UtcNow.Ticks;
        }

        void OnNetworkChanged()
        {
            NetInfo now = NetIdentity.Current();
            lock (gate)
            {
                if (!active) return;
                if (lan != null) lan.Refresh();
                if (engine != null) engine.NetworkChanged();
                bool same = string.Equals(now.Id, network.Id, StringComparison.OrdinalIgnoreCase);
                network = now;
                nextTune = DateTime.UtcNow;
                if (same || !now.Known) return;
                generation++;
                healing = false;
                tuning = false;
                Log.Write(Lang.F("log.network", now.Name));
                nextHeal = DateTime.UtcNow.AddSeconds(45);
                if (engine != null) engine.ResetHealth();
                if (!cfg.Profiles) return;
                AppConfig fresh;
                try
                {
                    fresh = AppConfig.Load();
                }
                catch (Exception)
                {
                    return;
                }
                string running = engine != null ? engine.Active.Id : cfg.Strategy;
                cfg = fresh;
                bool switched = NetworkProfiles.Apply(cfg, network);
                Persist();
                if (!switched && string.Equals(running, cfg.Strategy, StringComparison.OrdinalIgnoreCase))
                {
                    if (engine != null) engine.SetSoft(cfg.Soft);
                    return;
                }
                Log.Write(Lang.F("log.profile", network.Name, Strategy.Find(cfg.Strategy, cfg).Name));
                Restart();
                Event("ev.profile");
            }
        }

        void Restart()
        {
            if (lan != null)
            {
                lan.Dispose();
                lan = null;
            }
            if (engine != null)
            {
                engine.Stop();
                engine = null;
            }
            try
            {
                StartEngineLocked();
                fault = "";
            }
            catch (Exception ex)
            {
                fault = ex.Message;
                Log.Write(Lang.F("log.startfail", ex.Message));
            }
            StartLanLocked();
        }

        void Check(object state)
        {
            if (Interlocked.Exchange(ref checking, 1) == 1) return;
            try
            {
                lock (gate)
                {
                    if (!active || healing) return;
                    DateTime now = DateTime.UtcNow;
                    if (engine == null)
                    {
                        if (now < nextRetry) return;
                        nextRetry = now.AddSeconds(30);
                        Restart();
                        return;
                    }
                    if (!tuning && now >= nextTune) StartTune();
                    if (engine.FailStreak < HealThreshold) return;
                    if (!cfg.SelfHeal)
                    {
                        engine.ResetHealth();
                        if (now < nextWarn) return;
                        nextWarn = now.AddMinutes(10);
                        Log.Write(Lang.T("log.failing"));
                        Event("ev.failing");
                        return;
                    }
                    if (now < nextHeal) return;
                    nextHeal = now.AddMinutes(10);
                    engine.ResetHealth();
                    Thread t = new Thread(Heal);
                    t.IsBackground = true;
                    t.Name = "eclipse-heal";
                    t.Start();
                }
            }
            finally
            {
                Interlocked.Exchange(ref checking, 0);
            }
        }

        void StartTune()
        {
            tuning = true;
            Engine e = engine;
            AppConfig snapshot = cfg.Clone();
            int gen = generation;
            Thread t = new Thread(delegate() { Tune(e, snapshot, gen); });
            t.IsBackground = true;
            t.Name = "eclipse-tune";
            t.Start();
        }

        bool Outdated(Engine e, int gen)
        {
            return !active || generation != gen || engine != e;
        }

        static IPAddress[] Lookup(AppConfig snapshot)
        {
            using (DohClient doh = new DohClient(snapshot.Dns)) return Prober.ResolveAll(doh);
        }

        void Tune(Engine e, AppConfig snapshot, int gen)
        {
            string soft = null;
            string provider = null;
            bool done = false;
            try
            {
                IPAddress[] ips = Lookup(snapshot);
                if (ips != null)
                {
                    foreach (IPAddress ip in ips) e.Mark(ip);
                    if (snapshot.Gentle) soft = Prober.Measure(e, ips, delegate { return Outdated(e, gen); });
                    done = soft != null || !snapshot.Gentle;
                    if (snapshot.SeeksNearMedia && !Outdated(e, gen)) provider = NearDns.Pick(snapshot.Dns);
                }
            }
            catch (Exception ex)
            {
                Log.Write(Lang.F("probe.failed", ex.Message));
            }
            lock (gate)
            {
                if (generation == gen) tuning = false;
                if (Outdated(e, gen)) return;
                nextTune = done ? DateTime.UtcNow.AddHours(TuneHours) : DateTime.UtcNow.AddMinutes(RetryMinutes);
                if (provider != null) UseNear(provider);
                if (soft != null && soft != e.SoftKind) UseSoft(soft);
            }
        }

        void UseNear(string provider)
        {
            if (provider != near && provider.Length > 0) Log.Write(Lang.F("log.near", DohProvider.Find(provider).Name));
            near = provider;
            engine.SetNear(provider);
            if (lan != null) lan.SetNear(provider);
        }

        void UseSoft(string soft)
        {
            cfg.Soft = soft;
            engine.SetSoft(soft);
            NetworkProfiles.Record(cfg, network);
            Persist();
            Log.Write(Lang.F("log.soft", Soft.Describe(soft)));
        }

        void Heal()
        {
            int gen;
            AppConfig snapshot;
            Engine e;
            lock (gate)
            {
                if (!active || healing || engine == null) return;
                gen = generation;
                snapshot = cfg.Clone();
                e = engine;
            }
            ProbeReport report = null;
            try
            {
                IPAddress[] ips = Lookup(snapshot);
                bool fine = ips != null && Prober.Works(e, ips);
                lock (gate)
                {
                    if (Outdated(e, gen)) return;
                    if (ips == null)
                    {
                        nextHeal = DateTime.UtcNow.AddMinutes(RetryMinutes);
                        return;
                    }
                    healing = !fine;
                }
                if (fine)
                {
                    Log.Write(Lang.F("log.healkept", e.Active.Name));
                    return;
                }
                Log.Write(Lang.T("log.healstart"));
                report = Prober.Run(snapshot, e, delegate(string message) { }, delegate { return Outdated(e, gen); });
            }
            catch (Exception ex)
            {
                Log.Write(Lang.F("probe.failed", ex.Message));
            }
            lock (gate)
            {
                if (Outdated(e, gen)) return;
                healing = false;
                string key = "ev.healfail";
                DateTime now = DateTime.UtcNow;
                if (report != null && report.Error == null && report.Records.Count > 0)
                {
                    TestRecord current = report.Records.Find(delegate(TestRecord r) { return string.Equals(r.Id, cfg.Strategy, StringComparison.OrdinalIgnoreCase); });
                    bool currentOk = current != null && current.Ok;
                    string chosen = cfg.Strategy;
                    if (!currentOk && report.Best.Length > 0) chosen = report.Best;
                    if (!string.Equals(chosen, cfg.Strategy, StringComparison.OrdinalIgnoreCase)) key = "ev.healswitch";
                    else if (currentOk) key = "ev.healkept";
                    cfg.Strategy = chosen;
                    cfg.Best = report.Best;
                    cfg.Baseline = report.Baseline;
                    if (report.Soft.Length > 0) cfg.Soft = report.Soft;
                    cfg.Tests = report.Records;
                    cfg.Tested = DateTime.Now.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);
                    cfg.StrategyNet = network.Known ? network.Id : "";
                    NetworkProfiles.Record(cfg, network);
                    Persist();
                }
                nextHeal = now.AddMinutes(key == "ev.healfail" ? 30 : 10);
                if (key == "ev.healswitch")
                {
                    Restart();
                }
                else
                {
                    e.SetSoft(cfg.Soft);
                    e.ResetHealth();
                }
                Event(key);
                Log.Write(Lang.F("log." + key.Substring(3), Strategy.Find(cfg.Strategy, cfg).Name));
            }
        }

        public StatusSnapshot Snapshot(string error)
        {
            StatusSnapshot s = new StatusSnapshot();
            Engine e = engine;
            AppConfig c = cfg;
            bool on = active;
            s.Running = on && (healing || (e != null && e.Running));
            if (on && e != null && e.Running)
            {
                s.Strategy = e.Active.Id;
                s.Seen = Interlocked.Read(ref e.Stats.Seen);
                s.Shaped = Interlocked.Read(ref e.Stats.Shaped);
                s.Dns = Interlocked.Read(ref e.Stats.Dns);
                s.Quic = Interlocked.Read(ref e.Stats.Quic);
                s.Resets = Interlocked.Read(ref e.Stats.Resets);
                s.Ok = e.Succeeded;
                s.Failed = e.Failed;
            }
            else if (on && c != null)
            {
                s.Strategy = c.Strategy;
            }
            s.Healing = on && healing;
            s.Event = eventText;
            s.EventId = eventId;
            s.Network = on ? network.Name : "";
            LanShare l = lan;
            if (on && l != null)
            {
                s.Lan = l.Listening;
                s.LanIp = l.Addresses;
                s.LanQueries = l.Queries;
                s.LanConnections = l.Connections;
                s.LanError = l.Error;
            }
            string message = error ?? "";
            if (message.Length == 0 && on) message = fault;
            s.Error = message;
            return s;
        }
    }
}
