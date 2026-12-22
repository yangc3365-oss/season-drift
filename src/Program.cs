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
        public static void Main()
        {
            bool createdNew;
            _mutex = new Mutex(true, "SeasonDriftOverlay_SingleInstance_Mutex", out createdNew);
            if (!createdNew)
            {
                return;
            }

            try
            {
                string exePath = Assembly.GetExecutingAssembly().Location;
                string baseDir = Path.GetDirectoryName(exePath) ?? AppDomain.CurrentDomain.BaseDirectory;

                var app = new Application
                {
                    ShutdownMode = ShutdownMode.OnMainWindowClose
                };
                var win = new OverlayWindow(baseDir);
                app.Run(win);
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
