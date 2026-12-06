using System;
using System.IO;
using System.Text;

namespace ClaudeUtilisation.Core
{
    /// <summary>Tiny append-only error log (%LOCALAPPDATA%\ClaudeUtilisation\error.log), capped at 200 KB.</summary>
    internal static class Log
    {
        private static readonly object Gate = new object();
        public static string FilePath { get; set; }

        public static void Info(string message) => Write("INFO ", message);

        public static void Error(string message, Exception ex = null)
        {
            Write("ERROR", ex == null ? message : message + ": " + ex.GetType().Name + ": " + ex.Message);
        }

        private static void Write(string level, string message)
        {
            if (string.IsNullOrEmpty(FilePath)) return;
            lock (Gate)
            {
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                    var fi = new FileInfo(FilePath);
                    if (fi.Exists && fi.Length > 200 * 1024) fi.Delete();
                    File.AppendAllText(FilePath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {level} {message}\r\n", Encoding.UTF8);
                }
                catch
                {
                    // Logging must never break the app.
                }
            }
        }
    }
}
