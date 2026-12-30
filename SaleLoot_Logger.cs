using System;
using System.IO;
using System.Text;

namespace SaleLoot
{
    internal static class SaleLootLog
    {
        private static readonly object _lock = new object();
        private static string _logPath = null;
        private static bool _initFailed = false;

        private static string LogPath
        {
            get
            {
                if (_logPath != null) return _logPath;
                if (_initFailed) return null;
                try
                {
                    string dir = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                        "Mount and Blade II Bannerlord",
                        "Configs",
                        "SaleLoot");
                    if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                    _logPath = Path.Combine(dir, "saleloot.log");
                    return _logPath;
                }
                catch
                {
                    _initFailed = true;
                    return null;
                }
            }
        }

        public static void Clear()
        {
            try
            {
                var p = LogPath;
                if (p != null && File.Exists(p)) File.Delete(p);
            }
            catch { }
        }

        public static void Write(string message)
        {
            try
            {
                var s = SaleLootSettings.Instance;
                if (s == null || !s.VerboseLog) return;

                WriteRaw($"[{DateTime.Now:HH:mm:ss.fff}] {message}\r\n");
            }
            catch { }
        }

        public static void Error(string message)
        {
            WriteRaw($"[{DateTime.Now:HH:mm:ss.fff}] [ERROR] {message}\r\n");
        }

        public static void Exc(string where, Exception ex)
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendFormat("[{0:HH:mm:ss.fff}] [EXC] {1}: {2}\r\n", DateTime.Now, where, ex.Message);

                Exception current = ex;
                int depth = 0;
                while (current != null)
                {
                    if (depth > 0)
                        sb.AppendFormat("  InnerException[{0}] ({1}): {2}\r\n", depth, current.GetType().FullName, current.Message);
                    sb.Append(current.StackTrace);
                    sb.Append("\r\n");
                    current = current.InnerException;
                    depth++;
                }

                WriteRaw(sb.ToString());
            }
            catch { }
        }

        private static void WriteRaw(string text)
        {
            try
            {
                var p = LogPath;
                if (p == null) return;

                lock (_lock)
                {
                    File.AppendAllText(p, text, Encoding.UTF8);
                }
            }
            catch { }
        }
    }
}
