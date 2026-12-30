using System;
using System.ServiceProcess;
using System.Threading;
using System.Windows.Forms;

namespace EclipseConnection
{
    internal static class Program
    {
        public const string Version = Release.Version;
        const string MutexName = "Local\\EclipseConnection.Panel";

        [STAThread]
        static int Main(string[] args)
        {
            Win32.SetDllDirectory("");
            if (Has(args, "--service"))
            {
                Log.Init("service");
                AppDomain.CurrentDomain.UnhandledException += OnFatal;
                ServiceBase.Run(new EclipseService());
                return 0;
            }
            try
            {
                Lang.Apply(AppConfig.Load().Language);
            }
            catch (Exception)
            {
                Lang.Apply("auto");
            }
            Theme.Init();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            if (Has(args, "--uninstall")) return Remover.Start(Has(args, "--quiet"));
            bool created;
            using (Mutex mutex = new Mutex(true, MutexName, out created))
            {
                if (!created)
                {
                    Signal();
                    return 0;
                }
                Log.Init("panel");
                AppDomain.CurrentDomain.UnhandledException += OnFatal;
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
                {
                    Log.Write(Lang.F("log.unexpected", e.Exception));
                };
                using (EventWaitHandle show = new EventWaitHandle(false, EventResetMode.AutoReset, TrayApp.ShowEventName))
                {
                    Application.Run(new TrayApp(Has(args, "--autostart"), show));
                }
                mutex.ReleaseMutex();
            }
            return 0;
        }

        static void Signal()
        {
            try
            {
                using (EventWaitHandle show = EventWaitHandle.OpenExisting(TrayApp.ShowEventName))
                {
                    Win32.AllowSetForegroundWindow(-1);
                    show.Set();
                }
            }
            catch (Exception)
            {
            }
        }

        static void OnFatal(object sender, UnhandledExceptionEventArgs e)
        {
            Log.Write(Lang.F("log.fatal", e.ExceptionObject));
        }

        static bool Has(string[] args, string flag)
        {
            foreach (string a in args)
            {
                if (string.Equals(a, flag, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }
    }
}
