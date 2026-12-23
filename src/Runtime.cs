using System;

namespace EclipseConnection
{
    internal sealed class Runtime
    {
        readonly object gate = new object();
        readonly EngineHost host = new EngineHost();
        string lastError = "";
        bool serviceMode;
        bool pausedService;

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
                return host.Running;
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
                        pausedService = false;
                        if (ServiceTools.Running()) ServiceTools.Command(EclipseService.CommandReload);
                        else ServiceTools.Start();
                        return;
                    }
                    if (host.Active) return;
                    host.Start(cfg);
                }
                catch (Exception ex)
                {
                    lastError = ex.Message;
                    Log.Write(Lang.F("log.startfail", ex.Message));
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
                    pausedService = false;
                    ServiceTools.Stop();
                    return;
                }
                host.Stop(true);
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
                if (!host.Active) return;
                lastError = "";
                try
                {
                    host.Start(cfg);
                }
                catch (Exception ex)
                {
                    lastError = ex.Message;
                    Log.Write(Lang.F("log.startfail", ex.Message));
                    throw;
                }
            }
        }

        public void LanguageChanged()
        {
            if (serviceMode) ServiceTools.Command(EclipseService.CommandLanguage);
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
                if (!alive)
                {
                    s.Error = "";
                    s.Healing = false;
                    s.Lan = false;
                }
                return s;
            }
            return host.Snapshot(lastError);
        }

        public void InstallService()
        {
            Paths.RequireProtectedLocation();
            lock (gate)
            {
                host.Stop(false);
                ServiceTools.Install();
                serviceMode = true;
                Log.Write(Lang.T("log.svcinstalled"));
            }
        }

        public void RemoveService(AppConfig cfg, bool restartLocally)
        {
            lock (gate)
            {
                ServiceTools.Uninstall();
                serviceMode = false;
                Log.Write(Lang.T("log.svcremoved"));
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
                    if (was)
                    {
                        pausedService = true;
                        ServiceTools.Stop();
                    }
                    return was;
                }
                bool active = host.Active;
                host.Stop(false);
                return active;
            }
        }

        public void Shutdown()
        {
            lock (gate)
            {
                if (!serviceMode) host.Stop(true);
                else if (pausedService && !ServiceTools.Running()) ServiceTools.Start();
            }
        }
    }
}
