using System;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;

namespace EclipseConnection
{
    internal sealed class Controller
    {
        readonly Control ui;
        public AppConfig Config;
        public readonly Runtime Runtime;
        public StatusSnapshot Status = new StatusSnapshot();
        public NetInfo Network = new NetInfo();
        public UpdateInfo Update;
        public bool Busy;
        public string BusyText = "";
        public string Notice = "";
        public bool NoticeIsError;
        public bool AutostartOn;
        public bool Testing;
        public bool Reporting;
        public bool CheckingUpdate;
        public bool Scanning;
        public bool SpeedRunning;
        public bool SpeedComparing;
        public string SpeedNote = "";
        public bool SpeedNoteIsError;
        public SpeedState Speed = new SpeedState();
        public readonly LatencyMonitor Latency = new LatencyMonitor();
        public string AlertText = "";
        public bool AlertIsError;
        public int AlertId;
        bool polling;
        int stamp;
        DateTime configStamp;
        bool statusSeen;
        long seenEvent;
        DateTime nextNetwork = DateTime.MinValue;
        volatile bool cancelReport;
        volatile bool cancelTest;
        volatile bool cancelSpeed;
        bool pinging;
        string pingNetwork = "";

        readonly TrafficWatch trafficWatch = new TrafficWatch();
        public readonly NetMonitor Monitor;
        public TrafficSnapshot Traffic;
        bool monitoring;
        bool sampling;
        int trafficRun;

        public event EventHandler MonitorChanged;
        public event EventHandler TrafficChanged;
        public event EventHandler SpeedChanged;
        public event EventHandler LatencyChanged;
        public event EventHandler Changed;
        public event EventHandler LanguageChanged;

        public Controller(Control ui) : this(ui, HistoryStore.Default())
        {
        }

        internal Controller(Control ui, HistoryStore history)
        {
            this.ui = ui;
            Monitor = new NetMonitor(history);
            Monitor.Updated += delegate { Post(delegate { Fire(MonitorChanged); }); };
            Config = AppConfig.Load();
            configStamp = Paths.Stamp(Paths.Config);
            Runtime = new Runtime();
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool on = Autostart.Enabled();
                string other = Conflicts.Running();
                NetInfo net = NetIdentity.Current();
                Post(delegate
                {
                    AutostartOn = on;
                    Network = net;
                    if (other.Length > 0 && Notice.Length == 0)
                    {
                        Notice = Conflicts.Message(other);
                        NoticeIsError = true;
                    }
                    Raise();
                });
            });
        }

        public bool Running
        {
            get { return Status.Running; }
        }

        public string UpdateAvailable
        {
            get
            {
                Version latest = Updater.Parse(Config.UpdateLatest);
                Version mine = Updater.Parse(Program.Version);
                return latest != null && mine != null && latest > mine ? latest.ToString(3) : "";
            }
        }

        void Fire(EventHandler h)
        {
            if (h != null) h(this, EventArgs.Empty);
        }

        public void Raise()
        {
            Fire(Changed);
        }

        void Post(MethodInvoker action)
        {
            try
            {
                if (!ui.IsDisposed) ui.BeginInvoke(action);
            }
            catch (InvalidOperationException)
            {
            }
        }

        void Alert(string text, bool error)
        {
            AlertText = text;
            AlertIsError = error;
            AlertId++;
        }

        public void RefreshStatus()
        {
            try
            {
                StatusSnapshot s = Runtime.Snapshot();
                Interlocked.Increment(ref stamp);
                Status = s;
            }
            catch (Exception)
            {
            }
        }

        public string EventText(string evt, out bool error)
        {
            error = false;
            if (string.IsNullOrEmpty(evt)) return "";
            string[] p = evt.Split('|');
            string key = p[0];
            if (!key.StartsWith("ev.", StringComparison.Ordinal) || !Lang.Has(key)) return "";
            string method = p.Length > 1 && p[1].Length > 0 ? Strategy.Find(p[1], Config).Name : "";
            string net = p.Length > 2 && p[2].Length > 0 ? p[2] : Lang.T("net.unknown");
            error = key == "ev.healfail" || key == "ev.failing";
            return Lang.F(key, method, net);
        }

        void Notify()
        {
            if (!statusSeen)
            {
                statusSeen = true;
                seenEvent = Status.EventId;
                return;
            }
            if (Status.EventId == 0 || Status.EventId == seenEvent) return;
            seenEvent = Status.EventId;
            bool error;
            string text = EventText(Status.Event, out error);
            if (text.Length == 0) return;
            Notice = text;
            NoticeIsError = error;
            Alert(text, error);
        }

        public void Poll(bool full)
        {
            if (polling || Busy) return;
            polling = true;
            int before = stamp;
            DateTime known = configStamp;
            bool wantNet = full && DateTime.UtcNow >= nextNetwork;
            if (wantNet) nextNetwork = DateTime.UtcNow.AddSeconds(20);
            ThreadPool.QueueUserWorkItem(delegate
            {
                StatusSnapshot next = null;
                AppConfig fresh = null;
                DateTime freshStamp = known;
                NetInfo net = null;
                try
                {
                    next = Runtime.Snapshot();
                }
                catch (Exception)
                {
                }
                try
                {
                    DateTime st = Paths.Stamp(Paths.Config);
                    if (st != known && st != DateTime.MinValue)
                    {
                        fresh = AppConfig.Load();
                        freshStamp = st;
                    }
                }
                catch (Exception)
                {
                }
                if (wantNet) net = NetIdentity.Current();
                Post(delegate
                {
                    polling = false;
                    bool changed = false;
                    if (fresh != null && !Busy && configStamp == known)
                    {
                        Config = fresh;
                        configStamp = freshStamp;
                        ApplyMonitor();
                        changed = true;
                    }
                    if (net != null)
                    {
                        if (net.Id != Network.Id || net.Name != Network.Name || net.Category != Network.Category) changed = true;
                        Network = net;
                    }
                    if (next != null && !Busy && before == stamp && !next.SameAs(Status))
                    {
                        Status = next;
                        Notify();
                        changed = true;
                    }
                    if (changed) Raise();
                });
            });
        }

        void Work(string text, Action work, string done)
        {
            Work(text, work, done, false);
        }

        void Work(string text, Action work, string done, bool doneIsError)
        {
            if (Busy) return;
            Busy = true;
            BusyText = text;
            Notice = "";
            NoticeIsError = false;
            Raise();
            ThreadPool.QueueUserWorkItem(delegate
            {
                string error = null;
                try
                {
                    work();
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                }
                RefreshStatus();
                Post(delegate
                {
                    Busy = false;
                    BusyText = "";
                    Notify();
                    if (error != null)
                    {
                        Notice = error;
                        NoticeIsError = true;
                    }
                    else if (done != null)
                    {
                        Notice = done;
                        NoticeIsError = doneIsError;
                    }
                    Raise();
                });
            });
        }

        public void Toggle()
        {
            if (Status.Running) Stop();
            else Start();
        }

        bool Blocked()
        {
            string other = Conflicts.Running();
            if (other.Length == 0) return false;
            Notice = Conflicts.Message(other);
            NoticeIsError = true;
            Raise();
            return true;
        }

        public void Start()
        {
            if (Busy || Blocked()) return;
            Work(Lang.T("busy.starting"), delegate { Runtime.Start(Config); }, null);
        }

        public void Stop()
        {
            Work(Lang.T("busy.stopping"), delegate { Runtime.Stop(); }, null);
        }

        bool Store(bool keepNetworks)
        {
            try
            {
                if (keepNetworks) Config.SaveKeepingNetworks();
                else Config.Save();
                configStamp = Paths.Stamp(Paths.Config);
                return true;
            }
            catch (Exception ex)
            {
                Notice = Lang.F("err.save", ex.Message);
                NoticeIsError = true;
                Raise();
                return false;
            }
        }

        public void StartMonitor()
        {
            monitoring = true;
            ThreadPool.QueueUserWorkItem(delegate { TrafficTrace.Sweep(); });
            ApplyMonitor();
        }

        void ApplyMonitor()
        {
            if (monitoring) Monitor.Apply(MonitorSettings.From(Config));
        }

        public void SetMonitor(bool on)
        {
            Config.Monitor = on;
            Save(false);
        }

        public void StopWatching()
        {
            monitoring = false;
            trafficWatch.Dispose();
            Monitor.Dispose();
        }

        public void LoadHistory(DateTime fromUtc, DateTime toUtc, Action<HistorySlice, int, long> done)
        {
            HistoryStore store = Monitor.Store;
            ThreadPool.QueueUserWorkItem(delegate
            {
                int days;
                long bytes;
                HistorySlice slice = store.Read(fromUtc, toUtc);
                store.Measure(out days, out bytes);
                Post(delegate { done(slice, days, bytes); });
            });
        }

        public void ClearHistory(Action<string> done)
        {
            HistoryStore store = Monitor.Store;
            ThreadPool.QueueUserWorkItem(delegate
            {
                string error = null;
                try
                {
                    store.Clear();
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                }
                Post(delegate { done(error); });
            });
        }

        public void TrafficTick()
        {
            if (sampling) return;
            sampling = true;
            int run = trafficRun;
            ThreadPool.QueueUserWorkItem(delegate
            {
                TrafficSnapshot s = null;
                try
                {
                    s = trafficWatch.Sample();
                }
                catch (Exception ex)
                {
                    Log.Write(Lang.F("log.traffic", ex.Message));
                }
                Post(delegate
                {
                    sampling = false;
                    if (run != trafficRun)
                    {
                        ThreadPool.QueueUserWorkItem(delegate { trafficWatch.Stop(); });
                        return;
                    }
                    if (s == null) return;
                    Traffic = s;
                    Fire(TrafficChanged);
                });
            });
        }

        public void TrafficStop()
        {
            if (Traffic == null && !sampling) return;
            trafficRun++;
            Traffic = null;
            if (!sampling) ThreadPool.QueueUserWorkItem(delegate { trafficWatch.Stop(); });
        }

        public void Save(bool reload)
        {
            if (!Store(true)) return;
            ApplyMonitor();
            if (reload && Runtime.Running)
            {
                Work(Lang.T("busy.apply"), delegate { Runtime.Apply(Config); }, Lang.T("done.apply"));
            }
            else
            {
                Raise();
            }
        }

        public void ChooseStrategy(string id)
        {
            Config.Strategy = id;
            Config.StrategyNet = "";
            Notice = "";
            Save(true);
        }

        public void ForgetNetworks()
        {
            Config.Networks.Clear();
            Config.StrategyNet = "";
            if (!Store(false)) return;
            Notice = Lang.T("done.forget");
            NoticeIsError = false;
            if (Runtime.Running) Work(Lang.T("busy.apply"), delegate { Runtime.Apply(Config); }, Lang.T("done.forget"));
            else Raise();
        }

        public void SetLanguage(string code)
        {
            Config.Language = Lang.Normalize(code);
            Lang.Apply(Config.Language);
            Store(true);
            ThreadPool.QueueUserWorkItem(delegate { Runtime.LanguageChanged(); });
            EventHandler h = LanguageChanged;
            if (h != null) h(this, EventArgs.Empty);
        }

        public void SetAutostart(bool on)
        {
            Work(on ? Lang.T("busy.autoon") : Lang.T("busy.autooff"), delegate
            {
                if (on) Autostart.Enable();
                else Autostart.Disable();
                bool now = Autostart.Enabled();
                Post(delegate { AutostartOn = now; });
            }, on ? Lang.T("done.autoon") : Lang.T("done.autooff"));
        }

        public void SetService(bool on)
        {
            bool wasRunning = Runtime.Running;
            if (on)
            {
                Work(Lang.T("busy.svcon"), delegate
                {
                    Config.SaveKeepingNetworks();
                    Runtime.InstallService();
                }, Lang.T("done.svcon"));
            }
            else
            {
                Work(Lang.T("busy.svcoff"), delegate { Runtime.RemoveService(Config, wasRunning); }, Lang.T("done.svcoff"));
            }
        }

        public void CancelTest()
        {
            cancelTest = true;
        }

        public void PingTick()
        {
            if (pinging) return;
            string net = Network.Id ?? "";
            if (net != pingNetwork)
            {
                pingNetwork = net;
                Latency.Reset();
            }
            pinging = true;
            string dns = Config.Dns;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    Latency.Measure(dns);
                }
                catch (Exception)
                {
                }
                Post(delegate
                {
                    pinging = false;
                    Fire(LatencyChanged);
                });
            });
        }


        public void CancelSpeed()
        {
            cancelSpeed = true;
        }

        public void ClearSpeeds()
        {
            Config.Speeds.Clear();
            SpeedNote = "";
            Store(true);
            Raise();
        }

        public void StartSpeed(bool compare)
        {
            if (Busy || SpeedRunning) return;
            bool on = Status.Running;
            if (compare && !on)
            {
                SpeedNote = Lang.T("speed.needon");
                SpeedNoteIsError = true;
                Raise();
                return;
            }
            SpeedRunning = true;
            SpeedComparing = compare;
            SpeedNote = compare ? Lang.T("speed.first") : "";
            SpeedNoteIsError = false;
            Speed = new SpeedState();
            Speed.Stage = SpeedStage.Ping;
            cancelSpeed = false;
            if (compare)
            {
                Busy = true;
                BusyText = Lang.T("speed.comparing");
                Notice = "";
                NoticeIsError = false;
            }
            Raise();
            AppConfig snapshot = Config.Clone();
            ThreadPool.QueueUserWorkItem(delegate
            {
                SpeedRecord first = null;
                SpeedRecord second = null;
                string error = null;
                bool resume = false;
                Action<SpeedState> progress = delegate(SpeedState s)
                {
                    Post(delegate
                    {
                        if (!SpeedRunning) return;
                        Speed = s;
                        Fire(SpeedChanged);
                    });
                };
                try
                {
                    first = SpeedTest.Run(on, progress, delegate { return cancelSpeed; });
                    if (compare)
                    {
                        resume = Runtime.PauseForTest();
                        Post(delegate
                        {
                            SpeedNote = Lang.T("speed.second");
                            Raise();
                        });
                        Thread.Sleep(500);
                        second = SpeedTest.Run(false, progress, delegate { return cancelSpeed; });
                    }
                }
                catch (SpeedCancelled)
                {
                    error = Lang.T("speed.cancelled");
                }
                catch (SpeedLimited ex)
                {
                    error = Lang.F("speed.limited", ex.Minutes);
                }
                catch (Exception ex)
                {
                    error = Lang.F("speed.failed", ex.Message);
                }
                if (resume)
                {
                    try
                    {
                        Runtime.Start(snapshot);
                    }
                    catch (Exception ex)
                    {
                        error = ex.Message;
                    }
                }
                if (compare) RefreshStatus();
                Post(delegate { FinishSpeed(first, second, error, compare); });
            });
        }

        static string Change(double on, double off)
        {
            if (off <= 0) return "—";
            int percent = (int)Math.Round((on - off) * 100 / off);
            return Lang.F("fmt.percent", percent > 0 ? "+" : percent < 0 ? "−" : "", Math.Abs(percent));
        }

        internal static string Compare(SpeedRecord on, SpeedRecord off)
        {
            int ping = on.Ping - off.Ping;
            string sign = ping > 0 ? "+" : ping < 0 ? "−" : "";
            return Lang.F("speed.compared", Change(on.Down, off.Down), Change(on.Up, off.Up), sign + Math.Abs(ping).ToString(CultureInfo.InvariantCulture));
        }

        void FinishSpeed(SpeedRecord first, SpeedRecord second, string error, bool compare)
        {
            SpeedRunning = false;
            SpeedComparing = false;
            if (compare)
            {
                Busy = false;
                BusyText = "";
                Notify();
            }
            SpeedState last = new SpeedState();
            SpeedRecord shown = first ?? second;
            if (shown != null)
            {
                last.Down = shown.Down;
                last.Up = shown.Up;
                last.Ping = shown.Ping;
                last.Jitter = shown.Jitter;
                last.Server = shown.Server;
            }
            Speed = last;
            if (second != null) Config.AddSpeed(second);
            if (first != null) Config.AddSpeed(first);
            SpeedNote = error ?? (first != null && second != null ? Compare(first, second) : "");
            SpeedNoteIsError = error != null;
            if (first != null || second != null) Store(true);
            Raise();
        }

        public void DeepScan()
        {
            if (Busy || Blocked()) return;
            Busy = true;
            Testing = true;
            Scanning = true;
            cancelTest = false;
            BusyText = Lang.T("busy.testprep");
            Notice = "";
            NoticeIsError = false;
            Raise();
            AppConfig snapshot = Config.Clone();
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool resume = false;
                ScanReport report = null;
                string error = null;
                try
                {
                    resume = Runtime.PauseForTest();
                    report = Prober.DeepScan(snapshot, delegate(string message)
                    {
                        Post(delegate
                        {
                            BusyText = message;
                            Raise();
                        });
                    }, delegate { return cancelTest; });
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                }
                Post(delegate { FinishScan(report, error, resume); });
            });
        }

        void FinishScan(ScanReport report, string error, bool resume)
        {
            Busy = false;
            Testing = false;
            Scanning = false;
            BusyText = "";
            bool start = resume;
            if (error == null && report != null) error = report.Error;
            if (error != null)
            {
                Notice = error;
                NoticeIsError = true;
            }
            else if (report != null && report.Best != null)
            {
                Config.Custom = report.Best;
                Config.Strategy = "custom";
                Config.StrategyNet = "";
                Config.Best = "custom";
                Config.Tested = DateTime.Now.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);
                Config.Tests.RemoveAll(delegate(TestRecord r) { return r.Id == "custom"; });
                TestRecord record = new TestRecord();
                record.Id = "custom";
                record.Ok = true;
                record.Ms = report.Ms;
                Config.Tests.Add(record);
                start = true;
                Store(true);
                Notice = Lang.F("scan.done", report.Works, report.Total, report.Best.Describe());
                NoticeIsError = false;
            }
            else
            {
                Notice = Lang.T("scan.none");
                NoticeIsError = true;
            }
            Log.Write(Notice);
            Raise();
            if (start)
            {
                Work(Lang.T("busy.starting"), delegate { Runtime.Start(Config); }, Notice, NoticeIsError);
            }
            else
            {
                RefreshStatus();
                Raise();
            }
        }

        public void AutoTest()
        {
            if (Busy || Blocked()) return;
            Busy = true;
            Testing = true;
            cancelTest = false;
            BusyText = Lang.T("busy.testprep");
            Notice = "";
            NoticeIsError = false;
            Raise();
            AppConfig snapshot = Config.Clone();
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool resume = false;
                ProbeReport report = null;
                string error = null;
                try
                {
                    resume = Runtime.PauseForTest();
                    report = Prober.Run(snapshot, delegate(string message)
                    {
                        Post(delegate
                        {
                            BusyText = message;
                            Raise();
                        });
                    }, delegate { return cancelTest; });
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                }
                Post(delegate { FinishTest(report, error, resume); });
            });
        }

        void FinishTest(ProbeReport report, string error, bool resume)
        {
            Busy = false;
            Testing = false;
            BusyText = "";
            bool start = resume;
            if (error == null && report != null && report.Error != null) error = report.Error;
            if (report != null && report.Records.Count > 0 && error == null)
            {
                Config.Tests = report.Records;
                Config.Best = report.Best;
                Config.Baseline = report.Baseline;
                Config.Tested = DateTime.Now.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);
                if (report.Soft.Length > 0) Config.Soft = report.Soft;
                if (report.Best.Length > 0)
                {
                    Config.Strategy = report.Best;
                    Config.StrategyNet = "";
                    start = true;
                }
                try
                {
                    Config.SaveKeepingNetworks();
                    configStamp = Paths.Stamp(Paths.Config);
                }
                catch (Exception)
                {
                }
            }
            if (error != null)
            {
                Notice = error;
                NoticeIsError = true;
            }
            else if (report != null && report.Best.Length > 0)
            {
                Notice = Lang.F("done.best", Strategy.Find(report.Best, Config).Name);
                if (report.Baseline) Notice += " " + Lang.T("done.baseline");
                NoticeIsError = false;
            }
            else
            {
                Notice = Lang.T("done.nomethod");
                NoticeIsError = true;
            }
            Log.Write(Notice);
            Raise();
            if (start)
            {
                Work(Lang.T("busy.starting"), delegate { Runtime.Start(Config); }, Notice, NoticeIsError);
            }
            else
            {
                RefreshStatus();
                Raise();
            }
        }

        public bool StartReport(Action<string> progress, Action<string, string> done)
        {
            if (Busy || Blocked()) return false;
            Busy = true;
            Reporting = true;
            cancelReport = false;
            BusyText = Lang.T("rep.p.start");
            Notice = "";
            NoticeIsError = false;
            Raise();
            AppConfig snapshot = Config.Clone();
            StatusSnapshot last = Status;
            bool service = Runtime.ServiceMode;
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool resume = false;
                string text = null;
                string error = null;
                try
                {
                    resume = Runtime.PauseForTest();
                    text = ConnectionReport.Build(snapshot, service, last, delegate(string message)
                    {
                        Post(delegate
                        {
                            BusyText = message;
                            Raise();
                            progress(message);
                        });
                    }, delegate { return cancelReport; });
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                }
                if (resume)
                {
                    try
                    {
                        Runtime.Start(snapshot);
                    }
                    catch (Exception ex)
                    {
                        if (error == null) error = ex.Message;
                    }
                }
                RefreshStatus();
                Post(delegate
                {
                    Busy = false;
                    Reporting = false;
                    BusyText = "";
                    Notify();
                    Raise();
                    done(text, error);
                });
            });
            return true;
        }

        public void CancelReport()
        {
            cancelReport = true;
        }

        public void CheckUpdates(bool manual)
        {
            if (CheckingUpdate) return;
            CheckingUpdate = true;
            if (manual)
            {
                Notice = Lang.T("upd.checking");
                NoticeIsError = false;
            }
            Raise();
            ThreadPool.QueueUserWorkItem(delegate
            {
                UpdateInfo info = Updater.Check();
                Post(delegate
                {
                    CheckingUpdate = false;
                    Update = info;
                    if (info.Ok)
                    {
                        Config.UpdateLast = DateTime.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
                        Config.UpdateLatest = info.Latest;
                        Store(true);
                    }
                    if (info.Ok && info.Newer)
                    {
                        Notice = Lang.F("upd.available", info.Latest);
                        NoticeIsError = false;
                        Alert(Notice, false);
                    }
                    else if (manual)
                    {
                        Notice = info.Ok ? Lang.F("upd.latest", Program.Version) : Lang.F("upd.error", info.Error);
                        NoticeIsError = !info.Ok;
                    }
                    Raise();
                });
            });
        }

        public void AutoUpdateTick()
        {
            if (!Config.UpdateCheck || CheckingUpdate) return;
            DateTime last;
            if (DateTime.TryParseExact(Config.UpdateLast, "yyyyMMddHHmmss", CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out last) && DateTime.UtcNow - last < TimeSpan.FromHours(23))
            {
                return;
            }
            CheckUpdates(false);
        }

        public void OpenDataFolder()
        {
            try
            {
                Paths.EnsureData();
                Process.Start(new ProcessStartInfo("explorer.exe", "\"" + Paths.Data + "\"") { UseShellExecute = true });
            }
            catch (Exception)
            {
            }
        }
    }
}
