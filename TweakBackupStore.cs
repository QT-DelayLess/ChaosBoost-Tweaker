using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

namespace ChaosBoostTweaker
{
    public sealed class TweakBackupDatabase
    {
        public int SchemaVersion { get; set; } = 1;
        public Dictionary<string, TweakSnapshot> Tweaks { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }

    public sealed class TweakSnapshot
    {
        public string TweakId { get; set; } = string.Empty;
        public DateTimeOffset CapturedAtUtc { get; set; } = DateTimeOffset.UtcNow;
        public List<RegistryValueSnapshot> RegistryValues { get; set; } = new();
        public List<RegistryKeyPresenceSnapshot> KeyPresences { get; set; } = new();
        public List<ServiceStartSnapshot> Services { get; set; } = new();
        public Dictionary<string, string> Metadata { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }

    public sealed class RegistryValueSnapshot
    {
        public string Hive { get; set; } = string.Empty;
        public string SubKeyPath { get; set; } = string.Empty;
        public string ValueName { get; set; } = string.Empty;
        public bool Existed { get; set; }
        public string Kind { get; set; } = RegistryValueKind.Unknown.ToString();
        public string? SerializedValue { get; set; }
    }

    public sealed class RegistryKeyPresenceSnapshot
    {
        public string Hive { get; set; } = string.Empty;
        public string SubKeyPath { get; set; } = string.Empty;
        public bool Existed { get; set; }
    }

    public sealed class ServiceStartSnapshot
    {
        public string ServiceName { get; set; } = string.Empty;
        public bool Existed { get; set; }
        public int StartType { get; set; } = 3;
        public int? DelayedAutoStart { get; set; }
    }

    public static class TweakBackupStore
    {
        private static readonly object StoreLock = new();
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true
        };

        public static void CaptureIfNotBackedUp(string tweakId, Action<TweakSnapshot> capture)
        {
            lock (StoreLock)
            {
                TweakBackupDatabase db = LoadUnlocked();
                if (db.Tweaks.ContainsKey(tweakId))
                    return;

                var snapshot = new TweakSnapshot
                {
                    TweakId = tweakId,
                    CapturedAtUtc = DateTimeOffset.UtcNow
                };

                capture(snapshot);
                db.Tweaks[tweakId] = snapshot;
                SaveUnlocked(db);
                AppLogger.Info($"Yedek alındı: {tweakId} ({AppPaths.BackupFilePath})");
            }
        }

        public static bool TryGetBackup(string tweakId, out TweakSnapshot? snapshot)
        {
            lock (StoreLock)
            {
                TweakBackupDatabase db = LoadUnlocked();
                return db.Tweaks.TryGetValue(tweakId, out snapshot);
            }
        }

        public static void RemoveBackup(string tweakId)
        {
            lock (StoreLock)
            {
                TweakBackupDatabase db = LoadUnlocked();
                if (db.Tweaks.Remove(tweakId))
                    SaveUnlocked(db);
            }
        }

        public static void CaptureRegistryValue(TweakSnapshot snapshot, string hive, string subKeyPath, string valueName)
        {
            bool existed = RegistryHelper.TryReadValue(hive, subKeyPath, valueName, out object? value, out RegistryValueKind kind);
            snapshot.RegistryValues.Add(new RegistryValueSnapshot
            {
                Hive = hive,
                SubKeyPath = subKeyPath,
                ValueName = valueName,
                Existed = existed,
                Kind = kind.ToString(),
                SerializedValue = existed ? SerializeRegistryValue(value, kind) : null
            });
        }

        public static void CaptureKeyPresence(TweakSnapshot snapshot, string hive, string subKeyPath)
        {
            snapshot.KeyPresences.Add(new RegistryKeyPresenceSnapshot
            {
                Hive = hive,
                SubKeyPath = subKeyPath,
                Existed = RegistryHelper.SubKeyExists(hive, subKeyPath)
            });
        }

        public static void CaptureService(TweakSnapshot snapshot, string serviceName)
        {
            bool existed = RegistryHelper.TryReadServiceStart(serviceName, out int startType, out int? delayedAutoStart);
            snapshot.Services.Add(new ServiceStartSnapshot
            {
                ServiceName = serviceName,
                Existed = existed,
                StartType = startType,
                DelayedAutoStart = delayedAutoStart
            });
        }

        public static bool RestoreRegistryAndKeys(TweakSnapshot snapshot)
        {
            bool allOk = true;

            foreach (RegistryValueSnapshot item in snapshot.RegistryValues)
            {
                if (!item.Existed)
                {
                    if (!RegistryHelper.DeleteValue(item.Hive, item.SubKeyPath, item.ValueName))
                        allOk = false;
                    continue;
                }

                if (!Enum.TryParse(item.Kind, ignoreCase: true, out RegistryValueKind kind))
                {
                    AppLogger.Warn($"Bilinmeyen kayıt defteri türü geri yüklenemedi: {item.Kind} ({item.Hive}\\{item.SubKeyPath}\\{item.ValueName})");
                    allOk = false;
                    continue;
                }

                object? deserialized = DeserializeRegistryValue(item.SerializedValue, kind);
                if (deserialized == null)
                {
                    allOk = false;
                    continue;
                }

                if (!RegistryHelper.SetValue(item.Hive, item.SubKeyPath, item.ValueName, deserialized, kind))
                    allOk = false;
            }

            foreach (RegistryKeyPresenceSnapshot keyPresence in snapshot.KeyPresences)
            {
                if (!keyPresence.Existed)
                {
                    if (!RegistryHelper.DeleteSubKeyTree(keyPresence.Hive, keyPresence.SubKeyPath))
                        allOk = false;
                }
            }

            return allOk;
        }

        public static async Task<bool> RestoreServicesAsync(TweakSnapshot snapshot)
        {
            bool allOk = true;
            foreach (ServiceStartSnapshot svc in snapshot.Services)
            {
                if (!svc.Existed)
                    continue;

                bool startNow = svc.StartType == 2;
                bool ok = await SystemCommandRunner.ConfigureServiceAsync(
                    svc.ServiceName,
                    svc.StartType,
                    svc.DelayedAutoStart,
                    startService: startNow);
                if (!ok)
                    allOk = false;
            }
            return allOk;
        }

        private static string? SerializeRegistryValue(object? value, RegistryValueKind kind)
        {
            if (value == null)
                return null;

            return kind switch
            {
                RegistryValueKind.DWord => Convert.ToInt32(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture),
                RegistryValueKind.QWord => Convert.ToInt64(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture),
                RegistryValueKind.String or RegistryValueKind.ExpandString => value.ToString(),
                RegistryValueKind.MultiString => JsonSerializer.Serialize(value as string[] ?? Array.Empty<string>()),
                RegistryValueKind.Binary => Convert.ToBase64String(value as byte[] ?? Array.Empty<byte>()),
                _ => value.ToString()
            };
        }

        private static object? DeserializeRegistryValue(string? serialized, RegistryValueKind kind)
        {
            if (serialized == null)
                return null;

            try
            {
                return kind switch
                {
                    RegistryValueKind.DWord => int.Parse(serialized, NumberStyles.Integer, CultureInfo.InvariantCulture),
                    RegistryValueKind.QWord => long.Parse(serialized, NumberStyles.Integer, CultureInfo.InvariantCulture),
                    RegistryValueKind.String or RegistryValueKind.ExpandString => serialized,
                    RegistryValueKind.MultiString => JsonSerializer.Deserialize<string[]>(serialized) ?? Array.Empty<string>(),
                    RegistryValueKind.Binary => Convert.FromBase64String(serialized),
                    _ => serialized
                };
            }
            catch (Exception ex)
            {
                AppLogger.Error($"Yedek değeri ayrıştırılamadı (Kind={kind})", ex);
                return null;
            }
        }

        private static TweakBackupDatabase LoadUnlocked()
        {
            try
            {
                string path = AppPaths.BackupFilePath;
                if (!File.Exists(path))
                    return new TweakBackupDatabase();

                string json = File.ReadAllText(path);
                return JsonSerializer.Deserialize<TweakBackupDatabase>(json) ?? new TweakBackupDatabase();
            }
            catch (Exception ex)
            {
                AppLogger.Warn($"Yedek dosyası okunamadı, yeni veritabanı oluşturuluyor: {ex.Message}");
                return new TweakBackupDatabase();
            }
        }

        private static void SaveUnlocked(TweakBackupDatabase database)
        {
            try
            {
                AppPaths.EnsureDirectory(AppPaths.DataDirectory);
                string targetPath = AppPaths.BackupFilePath;
                string tempPath = targetPath + ".tmp";
                string json = JsonSerializer.Serialize(database, JsonOptions);
                File.WriteAllText(tempPath, json);
                File.Move(tempPath, targetPath, overwrite: true);
            }
            catch (Exception ex)
            {
                AppLogger.Error("Yedek dosyası kaydedilemedi.", ex);
            }
        }
    }
}
