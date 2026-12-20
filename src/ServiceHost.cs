using System;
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
        public string Error = "";

        public static StatusSnapshot From(Engine engine, string error)
        {
            StatusSnapshot s = new StatusSnapshot();
            if (engine != null && engine.Running)
            {
                s.Running = true;
                s.Strategy = engine.Active.Id;
                s.Seen = Interlocked.Read(ref engine.Stats.Seen);
                s.Shaped = Interlocked.Read(ref engine.Stats.Shaped);
                s.Dns = Interlocked.Read(ref engine.Stats.Dns);
                s.Quic = Interlocked.Read(ref engine.Stats.Quic);
            }
            s.Error = error ?? "";
            return s;
        }

        public bool SameAs(StatusSnapshot o)
        {
            return o != null && o.Running == Running && o.Strategy == Strategy && o.Seen == Seen && o.Shaped == Shaped
                && o.Dns == Dns && o.Quic == Quic && o.Error == Error;
        }

        public void Save()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("running=").Append(Running ? 1 : 0).Append('\n');
            sb.Append("strategy=").Append(Strategy).Append('\n');
            sb.Append("seen=").Append(Seen.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("shaped=").Append(Shaped.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("dns=").Append(Dns.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("quic=").Append(Quic.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("error=").Append(Error.Replace('\n', ' ').Replace('\r', ' ')).Append('\n');
            try
            {
                Paths.WriteAtomic(Paths.Status, sb.ToString());
            }
            catch (Exception)
            {
            }
        }

        public static DateTime Stamp()
        {
            try
            {
                return System.IO.File.GetLastWriteTimeUtc(Paths.Status);
            }
            catch (Exception)
            {
                return DateTime.MinValue;
            }
        }

        public static StatusSnapshot Load()
        {
            StatusSnapshot s = new StatusSnapshot();
            try
            {
                if (!System.IO.File.Exists(Paths.Status)) return s;
                foreach (string raw in System.IO.File.ReadAllLines(Paths.Status, Encoding.UTF8))
                {
                    int eq = raw.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = raw.Substring(0, eq);
                    string v = raw.Substring(eq + 1);
                    long n;
                    long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out n);
                    if (k == "running") s.Running = v == "1";
                    else if (k == "strategy") s.Strategy = v;
                    else if (k == "seen") s.Seen = n;
                    else if (k == "shaped") s.Shaped = n;
                    else if (k == "dns") s.Dns = n;
                    else if (k == "quic") s.Quic = n;
                    else if (k == "error") s.Error = v;
                }
            }
            catch (Exception)
            {
            }
            return s;
        }
    }

    internal sealed class EclipseService : ServiceBase
    {
        public const int CommandReload = 128;
        public const int CommandStatus = 129;

        readonly object gate = new object();
        Engine engine;
        string error;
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
            Log.Write("Servis başlatılıyor.");
            active = true;
            ThreadPool.QueueUserWorkItem(delegate { Launch(); });
        }

        void Launch()
        {
            lock (gate)
            {
                if (!active || engine != null) return;
                try
                {
                    string other = Conflicts.Running();
                    if (other.Length > 0) throw new EngineException(Conflicts.Message(other) + " Kapattığınızda koruma kendiliğinden açılır.");
                    AppConfig cfg = AppConfig.Load();
                    Engine e = new Engine(cfg, false);
                    e.Start();
                    engine = e;
                    error = null;
                    attempts = 0;
                    Log.Write("Koruma açıldı: " + e.Active.Name + ", " + e.TargetCount + " program kuralı.");
                }
                catch (Exception ex)
                {
                    if (ex.Message != error) Log.Write("Koruma açılamadı: " + ex.Message);
                    error = ex.Message;
                    engine = null;
                    attempts++;
                    if (retry != null) retry.Dispose();
                    retry = new Timer(delegate { Launch(); }, null, attempts < 6 ? 10000 : 60000, Timeout.Infinite);
                }
                StatusSnapshot.From(engine, error).Save();
            }
        }

        void Halt()
        {
            lock (gate)
            {
                if (retry != null)
                {
                    retry.Dispose();
                    retry = null;
                }
                if (engine != null)
                {
                    engine.Stop();
                    engine = null;
                    Log.Write("Koruma kapatıldı.");
                }
            }
        }

        protected override void OnStop()
        {
            active = false;
            Halt();
            StatusSnapshot.From(null, null).Save();
        }

        protected override void OnShutdown()
        {
            active = false;
            Halt();
        }

        protected override void OnCustomCommand(int command)
        {
            if (command == CommandReload)
            {
                Halt();
                lock (gate)
                {
                    attempts = 0;
                    error = null;
                }
                Launch();
            }
            else if (command == CommandStatus)
            {
                lock (gate)
                {
                    StatusSnapshot.From(engine, error).Save();
                }
            }
        }
    }
}
