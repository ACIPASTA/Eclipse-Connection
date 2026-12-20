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
        readonly ToolStripMenuItem toggleItem = new ToolStripMenuItem("Korumayı aç");
        readonly ToolStripMenuItem testItem = new ToolStripMenuItem("En iyi yöntemi bul");
        readonly Icon iconOn;
        readonly Icon iconOff;
        readonly System.Windows.Forms.Timer poll = new System.Windows.Forms.Timer();
        readonly RegisteredWaitHandle showWait;
        MainForm form;
        bool exiting;
        int shown = -1;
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
            tray.BalloonTipClicked += delegate { ShowPanel(); };
            ctl.Changed += delegate { SyncTray(); };
            SyncTray();
            tray.Visible = true;
            poll.Interval = SlowPoll;
            poll.Tick += delegate { ctl.Poll(PanelVisible); };
            poll.Start();
            showWait = ThreadPool.RegisterWaitForSingleObject(showEvent, delegate { Post(ShowPanel); }, null, Timeout.Infinite, false);
            if (!(autostart && ctl.Config.StartHidden)) ShowPanel();
            if (ctl.Config.AutoConnect && !ctl.Runtime.ServiceMode) ctl.Start();
            else ctl.Poll(true);
        }

        bool PanelVisible
        {
            get { return form != null && !form.IsDisposed && form.Visible && form.WindowState != FormWindowState.Minimized; }
        }

        void BuildMenu()
        {
            menu.Renderer = new DarkRenderer();
            menu.ShowImageMargin = false;
            menu.ShowCheckMargin = false;
            menu.Font = Theme.Font(9.5f, false);
            ToolStripMenuItem open = new ToolStripMenuItem("Paneli aç");
            open.Font = Theme.Font(9.5f, true);
            open.Click += delegate { ShowPanel(); };
            toggleItem.Click += delegate { ctl.Toggle(); };
            testItem.Click += delegate
            {
                ShowPanel();
                ctl.AutoTest();
            };
            ToolStripMenuItem exit = new ToolStripMenuItem("Çıkış");
            exit.Click += delegate { ExitApp(); };
            menu.Items.AddRange(new ToolStripItem[] { open, toggleItem, testItem, new ToolStripSeparator(), exit });
            foreach (ToolStripItem item in menu.Items)
            {
                if (item is ToolStripMenuItem) item.Padding = new Padding(Theme.S(6), Theme.S(4), Theme.S(10), Theme.S(4));
            }
            menu.Opening += delegate
            {
                toggleItem.Text = ctl.Status.Running ? "Korumayı kapat" : "Korumayı aç";
                toggleItem.Enabled = !ctl.Busy;
                testItem.Enabled = !ctl.Busy;
            };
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

        void SyncTray()
        {
            if (exiting) return;
            int state = ctl.Busy ? 2 : ctl.Status.Running ? 1 : 0;
            if (state != shown)
            {
                shown = state;
                tray.Icon = state == 1 ? iconOn : iconOff;
                tray.Text = state == 1 ? "Eclipse Connection · Koruma açık" : state == 2 ? "Eclipse Connection · Bekleyin" : "Eclipse Connection · Koruma kapalı";
            }
            string error = ctl.NoticeIsError ? ctl.Notice : "";
            if (error.Length > 0 && error != lastError && !PanelVisible)
            {
                tray.ShowBalloonTip(6000, "Eclipse Connection", error, ToolTipIcon.Warning);
            }
            lastError = error;
        }

        void ShowPanel()
        {
            if (exiting) return;
            if (form == null || form.IsDisposed)
            {
                form = new MainForm(ctl);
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
        }

        void OnPanelClosed(object sender, FormClosedEventArgs e)
        {
            if (sender == form) form = null;
            poll.Interval = SlowPoll;
            if (exiting) return;
            if (!ctl.Config.TrayHintShown)
            {
                ctl.Config.TrayHintShown = true;
                ctl.Save(false);
                tray.ShowBalloonTip(5000, "Eclipse Connection", "Tepside çalışmaya devam ediyor. Çıkmak için simgeye sağ tıklayın.", ToolTipIcon.Info);
            }
            Post(Win32.TrimMemory);
        }

        void ExitApp()
        {
            if (exiting) return;
            exiting = true;
            poll.Stop();
            if (form != null && !form.IsDisposed) form.Close();
            tray.Visible = false;
            try
            {
                ctl.Runtime.Shutdown();
            }
            catch (Exception ex)
            {
                Log.Write("Kapanışta hata: " + ex.Message);
            }
            ExitThread();
        }

        protected override void ExitThreadCore()
        {
            exiting = true;
            poll.Stop();
            poll.Dispose();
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
