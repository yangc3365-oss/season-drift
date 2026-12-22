using System;
using System.IO;
using System.Text;

namespace SeasonDrift
{
    public static class AppLogger
    {
        private static readonly object Sync = new object();

        public static string LogFilePath
        {
            get
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "SeasonDrift");
                return Path.Combine(dir, "error.log");
            }
        }

        public static void Warn(string message)
        {
            Write("WARN", message);
        }

        public static void Error(string message, Exception ex = null)
        {
            string full = ex == null ? message : (message + " | " + ex.GetType().Name + ": " + ex.Message);
            Write("ERROR", full);
        }

        private static void Write(string level, string message)
        {
            try
            {
                lock (Sync)
                {
                    string path = LogFilePath;
                    string dir = Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    {
                        Directory.CreateDirectory(dir);
                    }
                    string line = string.Format("[{0:yyyy-MM-dd HH:mm:ss}] [{1}] {2}{3}",
                        DateTime.Now, level, message, Environment.NewLine);
                    File.AppendAllText(path, line, Encoding.UTF8);
                }
            }
            catch
            {
                // Avoid recursive failures if the logging target itself is unwritable
            }
        }
    }
}
