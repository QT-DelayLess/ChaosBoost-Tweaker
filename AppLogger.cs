using System;
using System.IO;
using System.Text;

namespace ChaosBoostTweaker
{
    public static class AppLogger
    {
        private static readonly object WriteLock = new();
        private static string _activeLogPath = AppPaths.LogFilePath;

        public static string ActiveLogPath
        {
            get
            {
                lock (WriteLock)
                {
                    return _activeLogPath;
                }
            }
        }

        public static void Info(string message) => Write("INFO", message);

        public static void Warn(string message) => Write("WARN", message);

        public static void Error(string message, Exception? exception = null)
        {
            string fullMessage = exception == null
                ? message
                : $"{message} | {exception.GetType().Name}: {exception.Message}";
            Write("ERROR", fullMessage);
        }

        private static void Write(string level, string message)
        {
            string line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{level}] {message}{Environment.NewLine}";
            lock (WriteLock)
            {
                if (TryAppend(_activeLogPath, line))
                    return;

                string fallback = AppPaths.FallbackLogFilePath;
                if (!string.Equals(_activeLogPath, fallback, StringComparison.OrdinalIgnoreCase) &&
                    TryAppend(fallback, line))
                {
                    _activeLogPath = fallback;
                }
            }
        }

        private static bool TryAppend(string filePath, string content)
        {
            try
            {
                string? directory = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(directory))
                    Directory.CreateDirectory(directory);

                File.AppendAllText(filePath, content, Encoding.UTF8);
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
            {
                return false;
            }
        }
    }
}
