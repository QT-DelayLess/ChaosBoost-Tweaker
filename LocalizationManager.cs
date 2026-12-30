using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;

namespace ChaosBoostTweaker
{
    public sealed class UserSettings
    {
        public string? Language { get; set; }
    }

    public static class LocalizationManager
    {
        private const string DictionaryPrefix = "Localization/Strings.";
        private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

        public static string CurrentLanguage { get; private set; } = "en";
        public static event EventHandler? LanguageChanged;

        public static void Initialize()
        {
            string? saved = LoadSavedLanguage();
            string resolved = IsSupportedLanguage(saved)
                ? NormalizeLanguage(saved!)
                : (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("tr", StringComparison.OrdinalIgnoreCase)
                    ? "tr"
                    : "en");

            SetLanguage(resolved, persist: false);
        }

        public static void SetLanguage(string languageCode, bool persist = true)
        {
            string normalized = NormalizeLanguage(languageCode);
            var dictionaryUri = new Uri($"pack://application:,,,/ChaosBoostTweaker;component/{DictionaryPrefix}{normalized}.xaml", UriKind.Absolute);
            var newDictionary = new ResourceDictionary { Source = dictionaryUri };

            Application? app = Application.Current;
            if (app != null)
            {
                var merged = app.Resources.MergedDictionaries;
                ResourceDictionary? existing = merged.FirstOrDefault(d =>
                    d.Source != null &&
                    d.Source.OriginalString.Contains(DictionaryPrefix, StringComparison.OrdinalIgnoreCase));

                if (existing != null)
                {
                    int index = merged.IndexOf(existing);
                    merged[index] = newDictionary;
                }
                else
                {
                    merged.Add(newDictionary);
                }
            }

            CurrentLanguage = normalized;

            if (persist)
            {
                SaveLanguage(normalized);
                AppLogger.Info($"UI language switched to: {normalized}");
            }

            LanguageChanged?.Invoke(null, EventArgs.Empty);
        }

        public static string Get(string key) =>
            Application.Current?.TryFindResource(key) as string ?? key;

        public static string Format(string key, params object[] args)
        {
            string pattern = Get(key);
            try
            {
                return string.Format(CultureInfo.CurrentCulture, pattern, args);
            }
            catch (FormatException)
            {
                return pattern;
            }
        }

        private static bool IsSupportedLanguage(string? code) =>
            string.Equals(code, "en", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(code, "tr", StringComparison.OrdinalIgnoreCase);

        private static string NormalizeLanguage(string code) =>
            string.Equals(code, "tr", StringComparison.OrdinalIgnoreCase) ? "tr" : "en";

        private static string? LoadSavedLanguage()
        {
            try
            {
                string path = AppPaths.SettingsFilePath;
                if (!File.Exists(path))
                    return null;

                string json = File.ReadAllText(path);
                UserSettings? settings = JsonSerializer.Deserialize<UserSettings>(json);
                return settings?.Language;
            }
            catch (Exception ex)
            {
                AppLogger.Warn($"Settings file could not be read: {ex.Message}");
                return null;
            }
        }

        private static void SaveLanguage(string languageCode)
        {
            try
            {
                AppPaths.EnsureDirectory(AppPaths.DataDirectory);
                string targetPath = AppPaths.SettingsFilePath;
                string tempPath = targetPath + ".tmp";
                var settings = new UserSettings { Language = languageCode };
                File.WriteAllText(tempPath, JsonSerializer.Serialize(settings, JsonOptions));
                File.Move(tempPath, targetPath, overwrite: true);
            }
            catch (Exception ex)
            {
                AppLogger.Warn($"Settings file could not be saved: {ex.Message}");
            }
        }
    }
}
