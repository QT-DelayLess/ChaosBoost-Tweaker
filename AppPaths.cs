using System;
using System.IO;
using System.Reflection;

namespace ChaosBoostTweaker
{
    public static class AppPaths
    {
        private const string AppFolderName = "ChaosBoostTweaker";
        private static readonly object SyncLock = new();
        private static string? _resolvedDataDirectory;

        public static string AppVersion { get; } =
            Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "2.2.0";

        public static string TempRootDirectory { get; } =
            Path.Combine(Path.GetTempPath(), AppFolderName);

        public static string FallbackLogFilePath { get; } =
            Path.Combine(TempRootDirectory, "ChaosBoost_Log.txt");

        public static string DataDirectory
        {
            get
            {
                if (_resolvedDataDirectory != null)
                    return _resolvedDataDirectory;

                lock (SyncLock)
                {
                    if (_resolvedDataDirectory != null)
                        return _resolvedDataDirectory;

                    string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                    if (!string.IsNullOrWhiteSpace(localAppData))
                    {
                        string preferred = Path.Combine(localAppData, AppFolderName);
                        if (TryEnsureWritableDirectory(preferred))
                        {
                            _resolvedDataDirectory = preferred;
                            return _resolvedDataDirectory;
                        }
                    }

                    TryEnsureWritableDirectory(TempRootDirectory);
                    _resolvedDataDirectory = TempRootDirectory;
                    return _resolvedDataDirectory;
                }
            }
        }

        public static string LogFilePath => Path.Combine(DataDirectory, "ChaosBoost_Log.txt");
        public static string BackupFilePath => Path.Combine(DataDirectory, "TweakBackups.json");
        public static string SettingsFilePath => Path.Combine(DataDirectory, "settings.json");
        public static string DownloadsDirectory => Path.Combine(DataDirectory, "Downloads");
        public static string StagingDirectory => Path.Combine(TempRootDirectory, "Staging");

        public static void EnsureDirectory(string path)
        {
            Directory.CreateDirectory(path);
        }

        private static bool TryEnsureWritableDirectory(string path)
        {
            try
            {
                Directory.CreateDirectory(path);
                string probeFile = Path.Combine(path, $".write_probe_{Guid.NewGuid():N}");
                using (File.Create(probeFile, 1, FileOptions.DeleteOnClose))
                {
                }
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
            {
                return false;
            }
        }
    }
}
