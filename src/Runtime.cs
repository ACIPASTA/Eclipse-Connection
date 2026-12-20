using System;

namespace EclipseConnection
{
    internal sealed class Runtime
    {
        readonly object gate = new object();
        Engine engine;
        string lastError = "";
        bool serviceMode;

        public Runtime()
        {
            serviceMode = ServiceTools.Installed();
        }

        public bool ServiceMode
        {
            get { return serviceMode; }
        }

        public string LastError
        {
            get { return lastError; }
        }

        public bool Running
        {
            get
            {
                if (serviceMode) return ServiceTools.Running();
                Engine e = engine;
                return e != null && e.Running;
            }
        }

        public void Start(AppConfig cfg)
        {
            lock (gate)
            {
                lastError = "";
                try
                {
                    if (serviceMode)
                    {
                        if (ServiceTools.Running()) ServiceTools.Command(EclipseService.CommandReload);
                        else ServiceTools.Start();
                        return;
                    }
                    if (engine != null && engine.Running) return;
                    Engine e = new Engine(cfg, false);
                    e.Start();
                    engine = e;
                    Log.Write("Koruma açıldı: " + e.Active.Name + ", " + e.TargetCount + " program kuralı.");
                }
                catch (Exception ex)
                {
                    lastError = ex.Message;
                    Log.Write("Koruma açılamadı: " + ex.Message);
                    throw;
                }
            }
        }

        public void Stop()
        {
            lock (gate)
            {
                if (serviceMode)
                {
                    ServiceTools.Stop();
                    return;
                }
                if (engine != null)
                {
                    engine.Stop();
                    engine = null;
                    Log.Write("Koruma kapatıldı.");
                }
            }
        }

        public void Apply(AppConfig cfg)
        {
            lock (gate)
            {
                if (serviceMode)
                {
                    ServiceTools.Command(EclipseService.CommandReload);
                    return;
                }
                if (engine == null || !engine.Running) return;
                engine.Stop();
                engine = null;
            }
            Start(cfg);
        }

        public StatusSnapshot Snapshot()
        {
            if (serviceMode)
            {
                bool alive = ServiceTools.Running();
                if (alive)
                {
                    DateTime before = StatusSnapshot.Stamp();
                    ServiceTools.Command(EclipseService.CommandStatus);
                    for (int i = 0; i < 20 && StatusSnapshot.Stamp() == before; i++) System.Threading.Thread.Sleep(20);
                }
                StatusSnapshot s = StatusSnapshot.Load();
                s.Running = alive && s.Running;
                if (!alive) s.Error = "";
                return s;
            }
            return StatusSnapshot.From(engine, lastError);
        }

        public void InstallService()
        {
            Paths.RequireProtectedLocation();
            lock (gate)
            {
                if (engine != null)
                {
                    engine.Stop();
                    engine = null;
                }
                ServiceTools.Install();
                serviceMode = true;
                Log.Write("Windows servisi kuruldu ve başlatıldı.");
            }
        }

        public void RemoveService(AppConfig cfg, bool restartLocally)
        {
            lock (gate)
            {
                ServiceTools.Uninstall();
                serviceMode = false;
                Log.Write("Windows servisi kaldırıldı.");
            }
            if (restartLocally) Start(cfg);
        }

        public bool PauseForTest()
        {
            lock (gate)
            {
                if (serviceMode)
                {
                    bool was = ServiceTools.Running();
                    if (was) ServiceTools.Stop();
                    return was;
                }
                if (engine == null) return false;
                engine.Stop();
                engine = null;
                return true;
            }
        }

        public void Shutdown()
        {
            lock (gate)
            {
                if (!serviceMode && engine != null)
                {
                    engine.Stop();
                    engine = null;
                }
            }
        }
    }
}
