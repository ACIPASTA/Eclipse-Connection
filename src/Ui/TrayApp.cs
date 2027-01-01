using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace EclipseConnection
{
    internal sealed class TrayApp : ApplicationContext
    {
        public const string ShowEventName = "Local\\EclipseConnection.Show";

        const int FastPoll = 2000;
        const int SlowPoll = 15000;

        readonly Control invoker = new Control();
        readonly Controller ctl;
        readonly NotifyIcon tray = new NotifyIcon();
        readonly ContextMenuStrip menu = new ContextMenuStrip();
        readonly ToolStripMenuItem openItem = new ToolStripMenuItem();
        readonly ToolStripMenuItem toggleItem = new ToolStripMenuItem();
        readonly ToolStripMenuItem testItem = new ToolStripMenuItem();
        readonly ToolStripMenuItem exitItem = new ToolStripMenuItem();
        readonly Icon iconOn;
        readonly Icon iconOff;
        readonly System.Windows.Forms.Timer poll = new System.Windows.Forms.Timer();
        readonly System.Windows.Forms.Timer updates = new System.Windows.Forms.Timer();
        readonly RegisteredWaitHandle showWait;
        MainForm form;
        bool exiting;
        bool rebuilding;
        bool updateBalloon;
        int shown = -1;
        int alertShown;
        string lastError = "";

        public TrayApp(bool autostart, EventWaitHandle showEvent)
        {
            GC.KeepAlive(invoker.Handle);
            ctl = new Controller(invoker);
            int size = SystemInformation.SmallIconSize.Width;
            iconOn = IconArt.Make(size, true);
            iconOff = IconArt.Make(size, false);
            BuildMenu();
            tray.ContextMenuStrip = menu;
            tray.Icon = iconOff;
            tray.Text = "Eclipse Connection";
            tray.MouseClick += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) ShowPanel();
            };
            tray.BalloonTipClicked += delegate
            {
                if (updateBalloon) Updater.OpenPage();
                else ShowPanel();
            };
            ctl.Changed += delegate { SyncTray(); };
            ctl.LanguageChanged += delegate { Post(ApplyLanguage); };
            alertShown = ctl.AlertId;
            SyncTray();
            tray.Visible = true;
            poll.Interval = SlowPoll;
            poll.Tick += delegate
            {
                ctl.Poll(PanelVisible);
                MeasureLatency();
            };
            poll.Start();
            updates.Interval = 15000;
            updates.Tick += delegate
            {
                updates.Interval = 3600000;
                ctl.AutoUpdateTick();
            };
            updates.Start();
            ctl.StartMonitor();
            showWait = ThreadPool.RegisterWaitForSingleObject(showEvent, delegate { Post(ShowPanel); }, null, Timeout.Infinite, false);
            if (!(autostart && ctl.Config.StartHidden)) ShowPanel();
            if (ctl.Config.AutoConnect && !ctl.Runtime.ServiceMode) ctl.Start();
            else ctl.Poll(true);
        }

        bool PanelVisible
        {
            get { return form != null && !form.IsDisposed && form.Visible && form.WindowState != FormWindowState.Minimized; }
        }

        void MeasureLatency()
        {
            if (PanelVisible && form.Page == 0) ctl.PingTick();
        }

        void BuildMenu()
        {
            menu.Renderer = new DarkRenderer();
            menu.ShowImageMargin = false;
            menu.ShowCheckMargin = false;
            menu.Font = Theme.Font(9.5f, false);
            openItem.Font = Theme.Font(9.5f, true);
            openItem.Click += delegate { ShowPanel(); };
            toggleItem.Click += delegate { ctl.Toggle(); };
            testItem.Click += delegate
            {
                ShowPanel();
                ctl.AutoTest();
            };
            exitItem.Click += delegate { ExitApp(); };
            menu.Items.AddRange(new ToolStripItem[] { openItem, toggleItem, testItem, new ToolStripSeparator(), exitItem });
            foreach (ToolStripItem item in menu.Items)
            {
                if (item is ToolStripMenuItem) item.Padding = new Padding(Theme.S(6), Theme.S(4), Theme.S(10), Theme.S(4));
            }
            menu.Opening += delegate
            {
                toggleItem.Text = Lang.T(ctl.Status.Running ? "tray.off" : "tray.on");
                toggleItem.Enabled = !ctl.Busy;
                testItem.Enabled = !ctl.Busy;
            };
            MenuTexts();
        }

        void MenuTexts()
        {
            openItem.Text = Lang.T("tray.open");
            toggleItem.Text = Lang.T(ctl.Status.Running ? "tray.off" : "tray.on");
            testItem.Text = Lang.T("tray.test");
            exitItem.Text = Lang.T("tray.exit");
        }

        void ApplyLanguage()
        {
            MenuTexts();
            shown = -1;
            SyncTray();
            if (form == null || form.IsDisposed) return;
            int page = form.Page;
            Point location = form.Location;
            bool visible = form.Visible;
            rebuilding = true;
            form.Close();
            rebuilding = false;
            form = new MainForm(ctl, page);
            form.FormClosed += OnPanelClosed;
            form.StartPosition = FormStartPosition.Manual;
            form.Location = location;
            if (visible)
            {
                form.Show();
                form.Activate();
            }
        }

        void Post(MethodInvoker action)
        {
            try
            {
                if (!invoker.IsDisposed) invoker.BeginInvoke(action);
            }
            catch (InvalidOperationException)
            {
            }
        }

        void Balloon(string text, ToolTipIcon icon, bool update)
        {
            updateBalloon = update;
            tray.ShowBalloonTip(6000, "Eclipse Connection", text, icon);
        }

        void SyncTray()
        {
            if (exiting) return;
            int state = ctl.Busy || ctl.Status.Healing ? 2 : ctl.Status.Running ? 1 : 0;
            if (state != shown)
            {
                shown = state;
                tray.Icon = state == 1 ? iconOn : iconOff;
                tray.Text = "Eclipse Connection · " + Lang.T(state == 1 ? "tray.state.on" : state == 2 ? "tray.state.wait" : "tray.state.off");
            }
            string error = ctl.NoticeIsError ? ctl.Notice : "";
            if (ctl.AlertId != alertShown)
            {
                alertShown = ctl.AlertId;
                if (!PanelVisible && ctl.AlertText.Length > 0)
                {
                    bool update = !ctl.AlertIsError && ctl.UpdateAvailable.Length > 0 && ctl.AlertText == ctl.Notice && ctl.Notice.IndexOf(ctl.UpdateAvailable, StringComparison.Ordinal) >= 0;
                    Balloon(ctl.AlertText, ctl.AlertIsError ? ToolTipIcon.Warning : ToolTipIcon.Info, update);
                    if (ctl.AlertIsError) lastError = ctl.AlertText;
                }
            }
            if (error.Length > 0 && error != lastError && !PanelVisible)
            {
                Balloon(error, ToolTipIcon.Warning, false);
            }
            lastError = error;
        }

        void ShowPanel()
        {
            if (exiting) return;
            if (form == null || form.IsDisposed)
            {
                form = new MainForm(ctl, 0);
                form.FormClosed += OnPanelClosed;
                form.Show();
            }
            else
            {
                if (form.WindowState == FormWindowState.Minimized) form.WindowState = FormWindowState.Normal;
                if (!form.Visible) form.Show();
            }
            form.Activate();
            Win32.SetForegroundWindow(form.Handle);
            poll.Interval = FastPoll;
            ctl.Poll(true);
            MeasureLatency();
        }

        void OnPanelClosed(object sender, FormClosedEventArgs e)
        {
            if (rebuilding) return;
            if (sender == form) form = null;
            ctl.Latency.Reset();
            poll.Interval = SlowPoll;
            if (exiting) return;
            if (!ctl.Config.TrayHintShown)
            {
                ctl.Config.TrayHintShown = true;
                ctl.Save(false);
                Balloon(Lang.T("tray.hint"), ToolTipIcon.Info, false);
            }
            Post(Win32.TrimMemory);
        }

        void ExitApp()
        {
            if (exiting) return;
            exiting = true;
            poll.Stop();
            updates.Stop();
            if (form != null && !form.IsDisposed) form.Close();
            tray.Visible = false;
            ctl.StopWatching();
            try
            {
                ctl.Runtime.Shutdown();
            }
            catch (Exception ex)
            {
                Log.Write(Lang.F("log.exit", ex.Message));
            }
            ExitThread();
        }

        protected override void ExitThreadCore()
        {
            exiting = true;
            poll.Stop();
            poll.Dispose();
            updates.Stop();
            updates.Dispose();
            if (showWait != null) showWait.Unregister(null);
            tray.Visible = false;
            tray.Dispose();
            menu.Dispose();
            iconOn.Dispose();
            iconOff.Dispose();
            invoker.Dispose();
            base.ExitThreadCore();
        }
    }
}
