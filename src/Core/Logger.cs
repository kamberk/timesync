using System;
using System.IO;

namespace TimeSync.Core
{
    /// <summary>Tihi fajl-logger. Nikad ne baca exception ka pozivaocu.</summary>
    public static class Logger
    {
        private static readonly object _lock = new object();

        private static string LogPath =>
            Path.Combine(AppConfig.ConfigDir, "timesync.log");

        public static void Info(string msg) => Write("INFO", msg);
        public static void Warn(string msg) => Write("WARN", msg);
        public static void Error(string msg) => Write("ERROR", msg);

        public static void Error(string msg, Exception ex) =>
            Write("ERROR", msg + " | " + ex.Message);

        private static void Write(string level, string msg)
        {
            try
            {
                lock (_lock)
                {
                    Directory.CreateDirectory(AppConfig.ConfigDir);
                    string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{level}] {msg}{Environment.NewLine}";

                    // rotacija ako pređe 1 MB
                    if (File.Exists(LogPath) && new FileInfo(LogPath).Length > 1_000_000)
                    {
                        string old = LogPath + ".old";
                        if (File.Exists(old)) File.Delete(old);
                        File.Move(LogPath, old);
                    }
                    File.AppendAllText(LogPath, line);
                }
            }
            catch
            {
                // logovanje nikad ne sme da sruši app
            }
        }
    }
}
