using System;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;

namespace EclipseConnection
{
    internal sealed class Controller
    {
        readonly Control ui;
        public readonly AppConfig Config;
        public readonly Runtime Runtime;
        public StatusSnapshot Status = new StatusSnapshot();
        public bool Busy;
        public string BusyText = "";
        public string Notice = "";
        public bool NoticeIsError;
        public bool AutostartOn;
        public bool Testing;
        bool polling;
        int stamp;

        public event EventHandler Changed;

        public Controller(Control ui)
        {
            this.ui = ui;
            Config = AppConfig.Load();
            Runtime = new Runtime();
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool on = Autostart.Enabled();
                string other = Conflicts.Running();
                Post(delegate
                {
                    AutostartOn = on;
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

        public void Raise()
        {
            EventHandler h = Changed;
            if (h != null) h(this, EventArgs.Empty);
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

        public void Poll(bool full)
        {
            if (polling || Busy) return;
            polling = true;
            int before = stamp;
            StatusSnapshot current = Status;
            ThreadPool.QueueUserWorkItem(delegate
            {
                StatusSnapshot next = null;
                try
                {
                    if (full || Runtime.Running != current.Running) next = Runtime.Snapshot();
                }
                catch (Exception)
                {
                }
                Post(delegate
                {
                    polling = false;
                    if (next == null || Busy || before != stamp || next.SameAs(Status)) return;
                    Status = next;
                    Raise();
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
            Work("Koruma açılıyor…", delegate { Runtime.Start(Config); }, null);
        }

        public void Stop()
        {
            Work("Koruma kapatılıyor…", delegate { Runtime.Stop(); }, null);
        }

        public void Save(bool reload)
        {
            try
            {
                Config.Save();
            }
            catch (Exception ex)
            {
                Notice = "Ayarlar kaydedilemedi: " + ex.Message;
                NoticeIsError = true;
                Raise();
                return;
            }
            if (reload && Runtime.Running)
            {
                Work("Ayarlar uygulanıyor…", delegate { Runtime.Apply(Config); }, "Ayarlar uygulandı.");
            }
            else
            {
                Raise();
            }
        }

        public void SetAutostart(bool on)
        {
            Work(on ? "Başlangıca ekleniyor…" : "Başlangıçtan kaldırılıyor…", delegate
            {
                if (on) Autostart.Enable();
                else Autostart.Disable();
                bool now = Autostart.Enabled();
                Post(delegate { AutostartOn = now; });
            }, on ? "Eclipse Connection oturum açılışında başlayacak." : "Başlangıç görevi kaldırıldı.");
        }

        public void SetService(bool on)
        {
            bool wasRunning = Runtime.Running;
            if (on)
            {
                Work("Servis kuruluyor…", delegate
                {
                    Config.Save();
                    Runtime.InstallService();
                }, "Servis kuruldu. Koruma Windows açılışında kendiliğinden başlar.");
            }
            else
            {
                Work("Servis kaldırılıyor…", delegate { Runtime.RemoveService(Config, wasRunning); }, "Servis kaldırıldı.");
            }
        }

        public void AutoTest()
        {
            if (Busy || Blocked()) return;
            Busy = true;
            Testing = true;
            BusyText = "Test hazırlanıyor…";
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
                    });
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
            if (report != null && report.Records.Count > 0)
            {
                Config.Tests = report.Records;
                Config.Best = report.Best;
                Config.Baseline = report.Baseline;
                Config.Tested = DateTime.Now.ToString("dd.MM.yyyy HH:mm");
                if (report.Best.Length > 0)
                {
                    Config.Strategy = report.Best;
                    start = true;
                }
                try
                {
                    Config.Save();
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
                Notice = "En iyi yöntem: " + Strategy.Find(report.Best, Config).Name + ".";
                if (report.Baseline) Notice += " Not: Bu bağlantıda Discord engeli algılanmadı.";
                NoticeIsError = false;
            }
            else
            {
                Notice = "Hiçbir yöntem bağlantı kuramadı. Sağlayıcı veya DNS seçimini değiştirip tekrar deneyin.";
                NoticeIsError = true;
            }
            Log.Write(Notice);
            Raise();
            if (start)
            {
                Work("Koruma açılıyor…", delegate { Runtime.Start(Config); }, Notice, NoticeIsError);
            }
            else
            {
                RefreshStatus();
                Raise();
            }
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
