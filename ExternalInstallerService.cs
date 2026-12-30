using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace ChaosBoostTweaker
{
    public sealed record InstallerRunResult(
        bool Succeeded,
        bool CancelledByUser,
        bool RebootRequired,
        int? ExitCode,
        string Message);

    public sealed record LaunchResult(
        bool Launched,
        bool CancelledByUser,
        string? Error);

    public static class ExternalInstallerService
    {
        private const int ErrorCancelled = 1223;
        private static readonly HttpClient Http = CreateHttpClient();

        private static HttpClient CreateHttpClient()
        {
            var client = new HttpClient
            {
                Timeout = TimeSpan.FromMinutes(30)
            };
            client.DefaultRequestHeaders.UserAgent.ParseAdd($"ChaosBoostTweaker/{AppPaths.AppVersion}");
            return client;
        }

        public static bool IsValidSha256Hex(string? hash)
        {
            if (string.IsNullOrWhiteSpace(hash) || hash.Length != 64)
                return false;

            foreach (char c in hash)
            {
                if (!Uri.IsHexDigit(c))
                    return false;
            }
            return true;
        }

        public static async Task<string> ComputeSha256Async(string filePath, CancellationToken ct = default)
        {
            await using var stream = new FileStream(
                filePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 81920,
                useAsync: true);
            byte[] hash = await SHA256.HashDataAsync(stream, ct);
            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        public static async Task<string> DownloadAndVerifyAsync(
            ExternalToolSpec spec,
            Action<string> onProgress,
            CancellationToken ct = default)
        {
            if (!IsValidSha256Hex(spec.ExpectedSha256))
                throw new InvalidOperationException($"{spec.DisplayName} için geçerli bir SHA-256 özeti tanımlanmamış. İndirme güvenlik nedeniyle durduruldu.");

            var uri = new Uri(spec.DownloadUrl, UriKind.Absolute);
            if (uri.Scheme != Uri.UriSchemeHttps ||
                !string.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase) ||
                !uri.AbsolutePath.StartsWith("/", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("İzin verilmeyen indirme kaynağı. Yalnızca resmi github.com HTTPS adresleri kabul edilir.");
            }

            AppPaths.EnsureDirectory(AppPaths.DownloadsDirectory);
            AppPaths.EnsureDirectory(AppPaths.StagingDirectory);

            string targetPath = Path.Combine(AppPaths.DownloadsDirectory, spec.FileName);
            if (File.Exists(targetPath))
            {
                onProgress($"{spec.DisplayName}: önbellekteki dosya doğrulanıyor...");
                string cachedHash = await ComputeSha256Async(targetPath, ct);
                if (cachedHash.Equals(spec.ExpectedSha256, StringComparison.OrdinalIgnoreCase))
                {
                    AppLogger.Info($"{spec.DisplayName} {spec.Version}: önbellekteki kurulum dosyası SHA-256 doğrulamasından geçti.");
                    onProgress($"{spec.DisplayName}: doğrulanmış kurulum dosyası hazır.");
                    return targetPath;
                }

                AppLogger.Warn($"{spec.DisplayName}: önbellekteki dosyanın SHA-256 özeti eşleşmedi, siliniyor. Beklenen={spec.ExpectedSha256}, Bulunan={cachedHash}");
                TryDeleteFile(targetPath, "önbellek dosyası");
            }

            string tempPath = Path.Combine(AppPaths.StagingDirectory, $"{spec.FileName}.{Guid.NewGuid():N}.tmp");
            try
            {
                AppLogger.Info($"{spec.DisplayName} {spec.Version} indiriliyor: {spec.DownloadUrl}");
                onProgress($"{spec.DisplayName}: resmi GitHub sürümü indiriliyor...");

                using (HttpResponseMessage response = await Http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, ct))
                {
                    response.EnsureSuccessStatusCode();

                    Uri? finalUri = response.RequestMessage?.RequestUri;
                    if (finalUri != null && finalUri.Scheme != Uri.UriSchemeHttps)
                        throw new InvalidOperationException("Güvensiz yönlendirme tespit edildi (HTTPS dışı). İndirme iptal edildi.");

                    long? contentLength = response.Content.Headers.ContentLength;
                    if (contentLength.HasValue && contentLength.Value > spec.MaxAllowedBytes)
                        throw new InvalidDataException($"Kurulum dosyası beklenen boyut sınırını aşıyor ({contentLength.Value} bayt).");

                    await using Stream source = await response.Content.ReadAsStreamAsync(ct);
                    await using var destination = new FileStream(
                        tempPath,
                        FileMode.CreateNew,
                        FileAccess.Write,
                        FileShare.None,
                        bufferSize: 81920,
                        useAsync: true);

                    byte[] buffer = new byte[81920];
                    long totalBytes = 0;
                    int lastReportedPercent = -5;
                    int bytesRead;

                    while ((bytesRead = await source.ReadAsync(buffer, ct)) > 0)
                    {
                        totalBytes += bytesRead;
                        if (totalBytes > spec.MaxAllowedBytes)
                            throw new InvalidDataException("İndirme sırasında maksimum dosya boyutu sınırı aşıldı.");

                        await destination.WriteAsync(buffer.AsMemory(0, bytesRead), ct);

                        if (contentLength.HasValue && contentLength.Value > 0)
                        {
                            int percent = (int)(100L * totalBytes / contentLength.Value);
                            if (percent >= lastReportedPercent + 5 || percent == 100)
                            {
                                lastReportedPercent = percent;
                                onProgress($"{spec.DisplayName}: indiriliyor %{percent}");
                            }
                        }
                    }
                }

                onProgress($"{spec.DisplayName}: SHA-256 bütünlük doğrulaması yapılıyor...");
                string actualHash = await ComputeSha256Async(tempPath, ct);
                if (!actualHash.Equals(spec.ExpectedSha256, StringComparison.OrdinalIgnoreCase))
                {
                    TryDeleteFile(tempPath, "doğrulanamayan indirme");
                    AppLogger.Error($"{spec.DisplayName} SHA-256 uyuşmazlığı! Dosya silindi. Beklenen={spec.ExpectedSha256}, Bulunan={actualHash}");
                    throw new InvalidDataException("SHA-256 doğrulaması başarısız! Dosya silindi ve güvenlik nedeniyle çalıştırılmadı.");
                }

                File.Move(tempPath, targetPath, overwrite: true);
                AppLogger.Info($"{spec.DisplayName} {spec.Version} SHA-256 doğrulandı: {actualHash}");
                return targetPath;
            }
            finally
            {
                TryDeleteFile(tempPath, "geçici indirme dosyası");
            }
        }

        public static async Task<InstallerRunResult> RunInstallerAsync(
            ExternalToolSpec spec,
            string verifiedPath,
            Action<string> onProgress,
            CancellationToken ct = default)
        {
            if (!File.Exists(verifiedPath))
                return new InstallerRunResult(false, false, false, null, "Doğrulanmış kurulum dosyası bulunamadı.");

            onProgress($"{spec.DisplayName}: başlatma öncesi bütünlük tekrar doğrulanıyor...");
            string currentHash = await ComputeSha256Async(verifiedPath, ct);
            if (!currentHash.Equals(spec.ExpectedSha256, StringComparison.OrdinalIgnoreCase))
            {
                TryDeleteFile(verifiedPath, "kurcalanmış kurulum dosyası");
                AppLogger.Error($"{spec.DisplayName} başlatma öncesi SHA-256 uyuşmazlığı! Beklenen={spec.ExpectedSha256}, Bulunan={currentHash}");
                return new InstallerRunResult(false, false, false, null, "Başlatma öncesi SHA-256 doğrulaması başarısız! Dosya silindi.");
            }

            var psi = new ProcessStartInfo
            {
                FileName = verifiedPath,
                UseShellExecute = true,
                WorkingDirectory = Path.GetDirectoryName(verifiedPath) ?? string.Empty
            };

            bool isSilentInno = !string.IsNullOrWhiteSpace(spec.SilentInstallArguments);
            if (isSilentInno)
            {
                psi.Arguments = spec.SilentInstallArguments;
                psi.Verb = "runas";
            }

            onProgress($"{spec.DisplayName}: kurulum başlatılıyor...");
            AppLogger.Info($"{spec.DisplayName} kurulumu başlatılıyor: {verifiedPath} (Silent={isSilentInno})");

            Process? process;
            try
            {
                process = Process.Start(psi);
            }
            catch (Win32Exception ex) when (ex.NativeErrorCode == ErrorCancelled)
            {
                AppLogger.Info($"{spec.DisplayName} kurulumu kullanıcı tarafından iptal edildi (UAC 1223).");
                return new InstallerRunResult(false, true, false, null, $"{spec.DisplayName}: kurulum kullanıcı tarafından iptal edildi (UAC).");
            }
            catch (Exception ex)
            {
                AppLogger.Error($"{spec.DisplayName} kurulumu başlatılamadı.", ex);
                return new InstallerRunResult(false, false, false, null, $"{spec.DisplayName} kurulumu başlatılamadı: {ex.Message}");
            }

            if (process == null)
            {
                AppLogger.Error($"{spec.DisplayName} kurulum işlemi oluşturulamadı (Process.Start null döndü).");
                return new InstallerRunResult(false, false, false, null, $"{spec.DisplayName} kurulum işlemi başlatılamadı.");
            }

            using (process)
            {
                await process.WaitForExitAsync(ct);
                int exitCode = process.ExitCode;
                AppLogger.Info($"{spec.DisplayName} kurulum işlemi sonlandı. ExitCode={exitCode}");

                if (exitCode == 0)
                    return new InstallerRunResult(true, false, false, exitCode, $"{spec.DisplayName} kurulumu tamamlandı.");

                if (exitCode == 3010)
                    return new InstallerRunResult(true, false, true, exitCode, $"{spec.DisplayName} kurulumu tamamlandı (yeniden başlatma gerekiyor).");

                if (isSilentInno && (exitCode == 2 || exitCode == 5))
                    return new InstallerRunResult(false, true, false, exitCode, $"{spec.DisplayName} kurulumu kullanıcı tarafından iptal edildi (kod: {exitCode}).");

                return new InstallerRunResult(false, false, false, exitCode, $"{spec.DisplayName} kurulumu başarısız oldu (çıkış kodu: {exitCode}).");
            }
        }

        public static string? FindSplitWireExecutable()
        {
            const string exeName = "SplitWire-Turkey.exe";
            var candidates = new List<string>();

            AddRegistryInstallPath(candidates, Registry.CurrentUser, @"SOFTWARE\SplitWire-Turkey", "InstallPath", exeName);
            AddRegistryInstallPath(candidates, Registry.LocalMachine, @"SOFTWARE\SplitWire-Turkey", "InstallPath", exeName);
            AddRegistryInstallPath(candidates, Registry.LocalMachine, @"SOFTWARE\WOW6432Node\SplitWire-Turkey", "InstallPath", exeName);

            AddUninstallInstallLocation(candidates, Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall", "SplitWire", exeName);
            AddUninstallInstallLocation(candidates, Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall", "SplitWire", exeName);
            AddUninstallInstallLocation(candidates, Registry.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall", "SplitWire", exeName);

            string[] roots =
            {
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs")
            };

            foreach (string root in roots)
            {
                if (!string.IsNullOrWhiteSpace(root))
                    candidates.Add(Path.Combine(root, "SplitWire-Turkey", exeName));
            }

            foreach (string candidate in candidates.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (File.Exists(candidate))
                    return candidate;
            }

            return null;
        }

        public static LaunchResult LaunchApplication(string exePath)
        {
            if (!File.Exists(exePath))
                return new LaunchResult(false, false, "Çalıştırılabilir dosya bulunamadı.");

            try
            {
                var psi = new ProcessStartInfo(exePath)
                {
                    UseShellExecute = true,
                    WorkingDirectory = Path.GetDirectoryName(exePath) ?? string.Empty
                };

                using var process = Process.Start(psi);
                if (process == null)
                    return new LaunchResult(false, false, "Uygulama işlemi başlatılamadı.");

                AppLogger.Info($"Harici uygulama başlatıldı: {exePath}");
                return new LaunchResult(true, false, null);
            }
            catch (Win32Exception ex) when (ex.NativeErrorCode == ErrorCancelled)
            {
                AppLogger.Info($"Uygulama başlatma kullanıcı tarafından iptal edildi (UAC 1223): {exePath}");
                return new LaunchResult(false, true, "Başlatma kullanıcı tarafından iptal edildi (UAC).");
            }
            catch (Exception ex)
            {
                AppLogger.Error($"Harici uygulama başlatılamadı: {exePath}", ex);
                return new LaunchResult(false, false, ex.Message);
            }
        }

        private static void AddRegistryInstallPath(
            ICollection<string> candidates,
            RegistryKey root,
            string subKeyPath,
            string valueName,
            string exeName)
        {
            try
            {
                using RegistryKey? key = root.OpenSubKey(subKeyPath, writable: false);
                string? installPath = key?.GetValue(valueName) as string;
                if (!string.IsNullOrWhiteSpace(installPath))
                    candidates.Add(Path.Combine(installPath.Trim('"'), exeName));
            }
            catch (Exception ex)
            {
                AppLogger.Warn($"Kayıt defteri kurulum yolu okunamadı ({subKeyPath}): {ex.Message}");
            }
        }

        private static void AddUninstallInstallLocation(
            ICollection<string> candidates,
            RegistryKey root,
            string uninstallRootPath,
            string displayNameFilter,
            string exeName)
        {
            try
            {
                using RegistryKey? uninstallRoot = root.OpenSubKey(uninstallRootPath, writable: false);
                if (uninstallRoot == null)
                    return;

                foreach (string subKeyName in uninstallRoot.GetSubKeyNames())
                {
                    using RegistryKey? entry = uninstallRoot.OpenSubKey(subKeyName, writable: false);
                    string? displayName = entry?.GetValue("DisplayName") as string;
                    if (string.IsNullOrWhiteSpace(displayName) ||
                        !displayName.Contains(displayNameFilter, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    string? location = entry?.GetValue("InstallLocation") as string;
                    if (!string.IsNullOrWhiteSpace(location))
                        candidates.Add(Path.Combine(location.Trim('"'), exeName));
                }
            }
            catch (Exception ex)
            {
                AppLogger.Warn($"Uninstall anahtarı taranamadı ({uninstallRootPath}): {ex.Message}");
            }
        }

        private static void TryDeleteFile(string path, string reason)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch (Exception ex)
            {
                AppLogger.Warn($"Dosya silinemedi ({reason}): {path} | {ex.Message}");
            }
        }
    }
}
