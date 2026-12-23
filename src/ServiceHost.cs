using System;
using System.Collections.Generic;
using System.Globalization;
using System.ServiceProcess;
using System.Text;
using System.Threading;

namespace EclipseConnection
{
    internal sealed class StatusSnapshot
    {
        public bool Running;
        public string Strategy = "";
        public long Seen;
        public long Shaped;
        public long Dns;
        public long Quic;
        public long Resets;
        public long Ok;
        public long Failed;
        public bool Healing;
        public string Event = "";
        public long EventId;
        public string Network = "";
        public bool Lan;
        public string LanIp = "";
        public long LanQueries;
        public long LanConnections;
        public string LanError = "";
        public string Error = "";

        public bool SameAs(StatusSnapshot o)
        {
            return o != null && o.Serialize() == Serialize();
        }

        static string Clean(string v)
        {
            return (v ?? "").Replace('\n', ' ').Replace('\r', ' ');
        }

        static string N(long v)
        {
            return v.ToString(CultureInfo.InvariantCulture);
        }

        public string Serialize()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("running=").Append(Running ? 1 : 0).Append('\n');
            sb.Append("strategy=").Append(Clean(Strategy)).Append('\n');
            sb.Append("seen=").Append(N(Seen)).Append('\n');
            sb.Append("shaped=").Append(N(Shaped)).Append('\n');
            sb.Append("dns=").Append(N(Dns)).Append('\n');
            sb.Append("quic=").Append(N(Quic)).Append('\n');
            sb.Append("resets=").Append(N(Resets)).Append('\n');
            sb.Append("ok=").Append(N(Ok)).Append('\n');
            sb.Append("failed=").Append(N(Failed)).Append('\n');
            sb.Append("healing=").Append(Healing ? 1 : 0).Append('\n');
            sb.Append("event=").Append(Clean(Event)).Append('\n');
            sb.Append("eventid=").Append(N(EventId)).Append('\n');
            sb.Append("network=").Append(Clean(Network)).Append('\n');
            sb.Append("lan=").Append(Lan ? 1 : 0).Append('\n');
            sb.Append("lanip=").Append(Clean(LanIp)).Append('\n');
            sb.Append("lanqueries=").Append(N(LanQueries)).Append('\n');
            sb.Append("lanconnections=").Append(N(LanConnections)).Append('\n');
            sb.Append("lanerror=").Append(Clean(LanError)).Append('\n');
            sb.Append("error=").Append(Clean(Error)).Append('\n');
            return sb.ToString();
        }

        public void Save()
        {
            try
            {
                Paths.WriteAtomic(Paths.Status, Serialize());
            }
            catch (Exception)
            {
            }
        }

        public static DateTime Stamp()
        {
            return Paths.Stamp(Paths.Status);
        }

        public static StatusSnapshot Parse(IEnumerable<string> lines)
        {
            StatusSnapshot s = new StatusSnapshot();
            foreach (string raw in lines)
            {
                int eq = raw.IndexOf('=');
                if (eq <= 0) continue;
                string k = raw.Substring(0, eq);
                string v = raw.Substring(eq + 1);
                long n;
                long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out n);
                switch (k)
                {
                    case "running": s.Running = v == "1"; break;
                    case "strategy": s.Strategy = v; break;
                    case "seen": s.Seen = n; break;
                    case "shaped": s.Shaped = n; break;
                    case "dns": s.Dns = n; break;
                    case "quic": s.Quic = n; break;
                    case "resets": s.Resets = n; break;
                    case "ok": s.Ok = n; break;
                    case "failed": s.Failed = n; break;
                    case "healing": s.Healing = v == "1"; break;
                    case "event": s.Event = v; break;
                    case "eventid": s.EventId = n; break;
                    case "network": s.Network = v; break;
                    case "lan": s.Lan = v == "1"; break;
                    case "lanip": s.LanIp = v; break;
                    case "lanqueries": s.LanQueries = n; break;
                    case "lanconnections": s.LanConnections = n; break;
                    case "lanerror": s.LanError = v; break;
                    case "error": s.Error = v; break;
                }
            }
            return s;
        }

        public static StatusSnapshot Load()
        {
            try
            {
                if (System.IO.File.Exists(Paths.Status)) return Parse(System.IO.File.ReadAllLines(Paths.Status, Encoding.UTF8));
            }
            catch (Exception)
            {
            }
            return new StatusSnapshot();
        }
    }

    internal sealed class EclipseService : ServiceBase
    {
        public const int CommandReload = 128;
        public const int CommandStatus = 129;
        public const int CommandLanguage = 130;

        readonly object gate = new object();
        readonly EngineHost host = new EngineHost();
        volatile string error;
        Timer retry;
        int attempts;
        volatile bool active;

        public EclipseService()
        {
            ServiceName = ServiceTools.Name;
            CanStop = true;
            CanShutdown = true;
            AutoLog = false;
        }

        protected override void OnStart(string[] args)
        {
            ApplyLanguage();
            Log.Write(Lang.T("log.svcstart"));
            active = true;
            ThreadPool.QueueUserWorkItem(delegate { Launch(); });
        }

        static void ApplyLanguage()
        {
            try
            {
                Lang.Apply(AppConfig.Load().Language);
            }
            catch (Exception)
            {
            }
        }

        void Launch()
        {
            lock (gate)
            {
                if (!active || host.Active) return;
                try
                {
                    string other = Conflicts.Running();
                    if (other.Length > 0) throw new EngineException(Conflicts.Message(other) + " " + Lang.T("svc.resume"));
                    AppConfig cfg = AppConfig.Load();
                    Lang.Apply(cfg.Language);
                    host.Start(cfg);
                    error = null;
                    attempts = 0;
                }
                catch (Exception ex)
                {
                    if (ex.Message != error) Log.Write(Lang.F("log.startfail", ex.Message));
                    error = ex.Message;
                    attempts++;
                    if (retry != null) retry.Dispose();
                    retry = new Timer(delegate { Launch(); }, null, attempts < 6 ? 10000 : 60000, Timeout.Infinite);
                }
                host.Snapshot(error).Save();
            }
        }

        void Halt(bool log)
        {
            lock (gate)
            {
                if (retry != null)
                {
                    retry.Dispose();
                    retry = null;
                }
                host.Stop(log);
            }
        }

        protected override void OnStop()
        {
            active = false;
            Halt(true);
            new StatusSnapshot().Save();
        }

        protected override void OnShutdown()
        {
            active = false;
            Halt(true);
        }

        protected override void OnCustomCommand(int command)
        {
            if (command == CommandReload)
            {
                Halt(false);
                lock (gate)
                {
                    attempts = 0;
                    error = null;
                }
                Launch();
            }
            else if (command == CommandStatus)
            {
                host.Snapshot(error).Save();
            }
            else if (command == CommandLanguage)
            {
                ApplyLanguage();
                host.Snapshot(error).Save();
            }
        }
    }
}
