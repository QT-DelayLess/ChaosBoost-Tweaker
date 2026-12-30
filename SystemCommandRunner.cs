using Microsoft.Win32;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace ChaosBoostTweaker
{
    public sealed record CommandResult(
        bool Success,
        int ExitCode,
        string StdOut,
        string StdErr,
        string CombinedOutput,
        bool CancelledByUser = false,
        bool RebootRequired = false);

    public enum WingetInstallStatus
    {
        Installed,
        AlreadyUpToDate,
        NotAvailable,
        Failed
    }

    public sealed record WingetResult(
        WingetInstallStatus Status,
        int ExitCode,
        string Output);

    public static partial class SystemCommandRunner
    {
        private const int ErrorFileNotFound = 2;
        private const int ErrorCancelled = 1223;
        private const int ExitRebootRequired = 3010;
        private const int WingetAlreadyInstalledExitCode = -1978335189; // 0x8A15002B
        private static readonly Encoding OemEncoding = ResolveOemEncoding();

        private static Encoding ResolveOemEncoding()
        {
            try
            {
                Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
                return Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage);
            }
            catch (Exception ex)
            {
                AppLogger.Warn($"OEM kod sayfası yüklenemedi, UTF-8 kullanılacak: {ex.Message}");
                return Encoding.UTF8;
            }
        }

        [GeneratedRegex("^[A-Za-z0-9._+-]+$")]
        private static partial Regex ValidPackageIdRegex();

        public static async Task<CommandResult> RunProcessAsync(
            string fileName,
            string arguments,
            int[]? acceptedExitCodes = null,
            Encoding? outputEncoding = null,
            CancellationToken ct = default)
        {
            acceptedExitCodes ??= new[] { 0 };
            Encoding encoding = outputEncoding ?? OemEncoding;

            try
            {
                using var process = new Process
                {
                    StartInfo = new ProcessStartInfo(fileName, arguments)
                    {
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        WindowStyle = ProcessWindowStyle.Hidden,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        StandardOutputEncoding = encoding,
                        StandardErrorEncoding = encoding
                    }
                };

                if (!process.Start())
                {
                    AppLogger.Error($"İşlem başlatılamadı: {fileName} {arguments}");
                    return new CommandResult(false, -1, string.Empty, "İşlem başlatılamadı.", "İşlem başlatılamadı.");
                }

                Task<string> stdOutTask = process.StandardOutput.ReadToEndAsync(ct);
                Task<string> stdErrTask = process.StandardError.ReadToEndAsync(ct);
                await process.WaitForExitAsync(ct);

                string stdOut = (await stdOutTask).Trim();
                string stdErr = (await stdErrTask).Trim();
                string combined = string.Join(Environment.NewLine, new[] { stdOut, stdErr }.Where(s => !string.IsNullOrWhiteSpace(s)));
                bool success = acceptedExitCodes.Contains(process.ExitCode);
                bool rebootRequired = process.ExitCode == ExitRebootRequired;

                if (!success)
                {
                    AppLogger.Warn($"Komut başarısız oldu (ExitCode={process.ExitCode}): {fileName} {arguments}" +
                                   (string.IsNullOrEmpty(combined) ? string.Empty : $" | Çıktı: {Truncate(combined, 600)}"));
                }

                return new CommandResult(success, process.ExitCode, stdOut, stdErr, combined, RebootRequired: rebootRequired);
            }
            catch (Win32Exception ex) when (ex.NativeErrorCode == ErrorCancelled)
            {
                AppLogger.Info($"Komut kullanıcı tarafından iptal edildi (UAC 1223): {fileName}");
                return new CommandResult(false, ex.NativeErrorCode, string.Empty, ex.Message, ex.Message, CancelledByUser: true);
            }
            catch (Exception ex)
            {
                AppLogger.Error($"Komut çalıştırma hatası: {fileName} {arguments}", ex);
                return new CommandResult(false, -1, string.Empty, ex.Message, ex.Message);
            }
        }

        public static Task<CommandResult> RunPowerShellAsync(string script, CancellationToken ct = default)
        {
            string wrappedScript =
                "[Console]::OutputEncoding = [System.Text.Encoding]::UTF8; " +
                "$OutputEncoding = [System.Text.Encoding]::UTF8; " +
                script;
            string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(wrappedScript));
            return RunProcessAsync(
                "powershell.exe",
                $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand {encoded}",
                outputEncoding: Encoding.UTF8,
                ct: ct);
        }

        public static Task<CommandResult> RunDismAsync(string arguments, CancellationToken ct = default) =>
            RunProcessAsync("dism.exe", arguments, new[] { 0, ExitRebootRequired }, ct: ct);

        public static async Task<WingetResult> RunWingetInstallAsync(string packageId, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(packageId) || !ValidPackageIdRegex().IsMatch(packageId))
            {
                AppLogger.Error($"Geçersiz WinGet paket kimliği reddedildi: {packageId}");
                return new WingetResult(WingetInstallStatus.Failed, -1, "Geçersiz paket kimliği.");
            }

            string arguments = $"install --id {packageId} --exact --silent --accept-source-agreements --accept-package-agreements";
            try
            {
                using var process = new Process
                {
                    StartInfo = new ProcessStartInfo("winget.exe", arguments)
                    {
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        WindowStyle = ProcessWindowStyle.Hidden,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        StandardOutputEncoding = Encoding.UTF8,
                        StandardErrorEncoding = Encoding.UTF8
                    }
                };

                if (!process.Start())
                    return new WingetResult(WingetInstallStatus.Failed, -1, "winget.exe başlatılamadı.");

                Task<string> stdOutTask = process.StandardOutput.ReadToEndAsync(ct);
                Task<string> stdErrTask = process.StandardError.ReadToEndAsync(ct);
                await process.WaitForExitAsync(ct);

                string stdOut = (await stdOutTask).Trim();
                string stdErr = (await stdErrTask).Trim();
                string combined = string.Join(Environment.NewLine, new[] { stdOut, stdErr }.Where(s => !string.IsNullOrWhiteSpace(s)));

                if (process.ExitCode == 0)
                {
                    AppLogger.Info($"WinGet kurulumu başarılı: {packageId}");
                    return new WingetResult(WingetInstallStatus.Installed, 0, combined);
                }

                if (process.ExitCode == WingetAlreadyInstalledExitCode)
                {
                    AppLogger.Info($"WinGet paketi zaten kurulu ve güncel: {packageId}");
                    return new WingetResult(WingetInstallStatus.AlreadyUpToDate, process.ExitCode, combined);
                }

                AppLogger.Warn($"WinGet kurulumu başarısız: {packageId} (ExitCode={process.ExitCode}) | {Truncate(combined, 600)}");
                return new WingetResult(WingetInstallStatus.Failed, process.ExitCode, combined);
            }
            catch (Win32Exception ex) when (ex.NativeErrorCode == ErrorFileNotFound)
            {
                AppLogger.Error("winget.exe bulunamadı. App Installer kurulu olmayabilir.", ex);
                return new WingetResult(WingetInstallStatus.NotAvailable, ex.NativeErrorCode, "winget.exe bulunamadı.");
            }
            catch (Exception ex)
            {
                AppLogger.Error($"WinGet çalıştırma hatası: {packageId}", ex);
                return new WingetResult(WingetInstallStatus.Failed, -1, ex.Message);
            }
        }

        public static async Task<bool> ConfigureServiceAsync(
            string serviceName,
            int startType,
            int? delayedAutoStart = null,
            bool stopService = false,
            bool startService = false,
            CancellationToken ct = default)
        {
            string? mode = startType switch
            {
                2 when delayedAutoStart == 1 => "delayed-auto",
                2 => "auto",
                3 => "demand",
                4 => "disabled",
                _ => null
            };

            if (mode == null)
            {
                AppLogger.Warn($"Desteklenmeyen servis başlangıç türü ({startType}) için varsayılan 'demand' kullanılacak: {serviceName}");
                mode = "demand";
            }

            CommandResult configResult = await RunProcessAsync("sc.exe", $"config \"{serviceName}\" start= {mode}", ct: ct);
            if (!configResult.Success)
                return false;

            if (stopService)
                await RunProcessAsync("sc.exe", $"stop \"{serviceName}\"", new[] { 0, 1062 }, ct: ct);

            if (startService)
                await RunProcessAsync("sc.exe", $"start \"{serviceName}\"", new[] { 0, 1056 }, ct: ct);

            return true;
        }

        private static string Truncate(string text, int maxLength) =>
            text.Length <= maxLength ? text : text[..maxLength] + "...";
    }

    public static class RegistryHelper
    {
        public static RegistryKey OpenHive(string hiveName) => hiveName.ToUpperInvariant() switch
        {
            "HKLM" or "HKEY_LOCAL_MACHINE" => Registry.LocalMachine,
            "HKCU" or "HKEY_CURRENT_USER" => Registry.CurrentUser,
            "HKCR" or "HKEY_CLASSES_ROOT" => Registry.ClassesRoot,
            _ => throw new ArgumentOutOfRangeException(nameof(hiveName), hiveName, "Desteklenmeyen kayıt defteri kökü.")
        };

        public static bool TryReadValue(
            string hive,
            string subKeyPath,
            string valueName,
            out object? value,
            out RegistryValueKind kind)
        {
            value = null;
            kind = RegistryValueKind.Unknown;

            try
            {
                using RegistryKey? key = OpenHive(hive).OpenSubKey(subKeyPath, writable: false);
                if (key == null)
                    return false;

                object? raw = key.GetValue(valueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                if (raw == null)
                    return false;

                value = raw;
                kind = key.GetValueKind(valueName);
                return true;
            }
            catch (Exception ex)
            {
                AppLogger.Warn($"Kayıt defteri okunamadı ({hive}\\{subKeyPath}\\{valueName}): {ex.Message}");
                return false;
            }
        }

        public static bool SubKeyExists(string hive, string subKeyPath)
        {
            try
            {
                using RegistryKey? key = OpenHive(hive).OpenSubKey(subKeyPath, writable: false);
                return key != null;
            }
            catch (Exception ex)
            {
                AppLogger.Warn($"Kayıt defteri anahtarı kontrol edilemedi ({hive}\\{subKeyPath}): {ex.Message}");
                return false;
            }
        }

        public static bool SetValue(
            string hive,
            string subKeyPath,
            string valueName,
            object value,
            RegistryValueKind kind)
        {
            try
            {
                using RegistryKey? key = OpenHive(hive).CreateSubKey(subKeyPath, writable: true);
                if (key == null)
                    return false;

                key.SetValue(valueName, value, kind);
                return true;
            }
            catch (Exception ex)
            {
                AppLogger.Error($"Kayıt defteri yazılamadı ({hive}\\{subKeyPath}\\{valueName})", ex);
                return false;
            }
        }

        public static bool DeleteValue(string hive, string subKeyPath, string valueName)
        {
            try
            {
                using RegistryKey? key = OpenHive(hive).OpenSubKey(subKeyPath, writable: true);
                if (key == null)
                    return true;

                key.DeleteValue(valueName, throwOnMissingValue: false);
                return true;
            }
            catch (Exception ex)
            {
                AppLogger.Error($"Kayıt defteri değeri silinemedi ({hive}\\{subKeyPath}\\{valueName})", ex);
                return false;
            }
        }

        public static bool DeleteSubKeyTree(string hive, string subKeyPath)
        {
            try
            {
                if (!SubKeyExists(hive, subKeyPath))
                    return true;

                OpenHive(hive).DeleteSubKeyTree(subKeyPath, throwOnMissingSubKey: false);
                return true;
            }
            catch (Exception ex)
            {
                AppLogger.Error($"Kayıt defteri anahtarı silinemedi ({hive}\\{subKeyPath})", ex);
                return false;
            }
        }

        public static bool TryReadServiceStart(string serviceName, out int startType, out int? delayedAutoStart)
        {
            startType = 3;
            delayedAutoStart = null;

            string path = $@"SYSTEM\CurrentControlSet\Services\{serviceName}";
            if (!TryReadValue("HKLM", path, "Start", out object? startVal, out _) || startVal == null)
                return false;

            startType = Convert.ToInt32(startVal);
            if (TryReadValue("HKLM", path, "DelayedAutostart", out object? delayedVal, out _) && delayedVal != null)
                delayedAutoStart = Convert.ToInt32(delayedVal);

            return true;
        }
    }
}
