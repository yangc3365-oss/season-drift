using System;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows;

namespace SeasonDrift
{
    internal static class Program
    {
        private static Mutex _mutex;

        [STAThread]
        public static int Main(string[] args)
        {
            bool smokeTest = false;
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (string.Equals(args[i], "--smoke-test", StringComparison.OrdinalIgnoreCase))
                    {
                        smokeTest = true;
                        break;
                    }
                }
            }

            if (!smokeTest)
            {
                bool createdNew;
                _mutex = new Mutex(true, "SeasonDriftOverlay_SingleInstance_Mutex", out createdNew);
                if (!createdNew)
                {
                    return 0;
                }
            }

            try
            {
                string exePath = Assembly.GetExecutingAssembly().Location;
                string baseDir = Path.GetDirectoryName(exePath) ?? AppDomain.CurrentDomain.BaseDirectory;

                var app = new Application
                {
                    ShutdownMode = ShutdownMode.OnMainWindowClose
                };
                var win = new OverlayWindow(baseDir, smokeTest);
                app.Run(win);
                return 0;
            }
            catch (Exception ex)
            {
                AppLogger.Error("Fatal unhandled exception in SeasonDrift", ex);
                return 1;
            }
            finally
            {
                if (_mutex != null)
                {
                    _mutex.ReleaseMutex();
                    _mutex.Dispose();
                }
            }
        }
    }
}
