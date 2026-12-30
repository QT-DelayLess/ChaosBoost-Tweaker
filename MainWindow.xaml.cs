using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace ChaosBoostTweaker
{
    public partial class MainWindow : Window
    {
        private const string BalancedPowerSchemeGuid = "381b4222-f694-41f0-9685-ff5bb260df2e";
        private const string UltimatePowerSourceGuid = "e9a42b02-d5df-448d-aa00-03f14749eb61";
        private const string UltimatePowerTargetGuid = "a760cf1b-247a-4793-bc2f-c6c0cff210b1";
        private const string Win11ClassicMenuClsidPath = @"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}";
        private const string Win11ClassicMenuInprocPath = Win11ClassicMenuClsidPath + @"\InprocServer32";

        private static readonly Regex GuidRegex = new(
            "[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}",
            RegexOptions.Compiled);

        private static readonly Regex HypervisorRegex = new(
            @"hypervisorlaunchtype\s+(\S+)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private bool _packageOpInProgress;

        public MainWindow()
        {
            InitializeComponent();
            TxtVersion.Text = $"SİSTEM YÖNETİCİSİ • v{AppPaths.AppVersion}";
            AppLogger.Info("==================================================");
            AppLogger.Info($"ChaosBoost Tweaker v{AppPaths.AppVersion} başlatıldı. Veri dizini: {AppPaths.DataDirectory}");
        }

        private void DurumGuncelle(string mesaj, bool aktifMi, bool hataMi = false)
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.Invoke(() => DurumGuncelle(mesaj, aktifMi, hataMi));
                return;
            }

            TxtDurum.Text = mesaj;
            DurumCubugu.Visibility = aktifMi ? Visibility.Visible : Visibility.Hidden;

            if (hataMi)
                TxtDurum.Foreground = new SolidColorBrush(Color.FromRgb(255, 102, 102));
            else
                TxtDurum.Foreground = new SolidColorBrush(aktifMi
                    ? Color.FromRgb(136, 204, 255)
                    : Color.FromRgb(0, 255, 204));

            if (hataMi)
                AppLogger.Error(mesaj);
            else
                AppLogger.Info(mesaj);
        }

        private async void RunGuardedAsync(Func<Task> action, string context)
        {
            try
            {
                await action();
            }
            catch (Exception ex)
            {
                AppLogger.Error($"{context} sırasında beklenmeyen hata.", ex);
                DurumGuncelle($"{context}: {ex.Message}", false, true);
            }
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                DragMove();
        }

        private void KapatButonu_Click(object sender, RoutedEventArgs e)
        {
            AppLogger.Info("ChaosBoost Tweaker kapatıldı.");
            Application.Current.Shutdown();
        }

        private void MenuAktifEt(Visibility h, Visibility p, Visibility c, Visibility l)
        {
            PanelHizliAyarlar.Visibility = h;
            PanelPerformans.Visibility = p;
            PanelCephanelik.Visibility = c;
            PanelLTSC.Visibility = l;
        }

        private void MenuHizliAyarlar_Click(object sender, RoutedEventArgs e) => MenuAktifEt(Visibility.Visible, Visibility.Hidden, Visibility.Hidden, Visibility.Hidden);
        private void MenuPerformans_Click(object sender, RoutedEventArgs e) => MenuAktifEt(Visibility.Hidden, Visibility.Visible, Visibility.Hidden, Visibility.Hidden);
        private void MenuCephanelik_Click(object sender, RoutedEventArgs e) => MenuAktifEt(Visibility.Hidden, Visibility.Hidden, Visibility.Visible, Visibility.Hidden);
        private void MenuLTSC_Click(object sender, RoutedEventArgs e) => MenuAktifEt(Visibility.Hidden, Visibility.Hidden, Visibility.Hidden, Visibility.Visible);

        private void BtnOpenDataFolder_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                AppPaths.EnsureDirectory(AppPaths.DataDirectory);
                using var process = Process.Start(new ProcessStartInfo("explorer.exe", $"\"{AppPaths.DataDirectory}\"")
                {
                    UseShellExecute = true
                });
                DurumGuncelle($"Veri klasörü açıldı: {AppPaths.DataDirectory}", false);
            }
            catch (Exception ex)
            {
                AppLogger.Error("Veri klasörü açılamadı.", ex);
                DurumGuncelle($"Veri klasörü açılamadı: {ex.Message}", false, true);
            }
        }

        // =========================================================
        // 1. HIZLI AYARLAR (YEDEKLEMELİ VE GERİ ALINABİLİR)
        // =========================================================
        private void BtnRestorePoint_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            DurumGuncelle("Sistem geri yükleme noktası oluşturuluyor...", true);
            CommandResult result = await SystemCommandRunner.RunPowerShellAsync(
                "Checkpoint-Computer -Description 'ChaosBoost Tweaker' -RestorePointType 'MODIFY_SETTINGS'");
            DurumGuncelle(
                result.Success
                    ? "Geri yükleme noktası oluşturuldu."
                    : "Geri yükleme noktası oluşturulamadı (Sistem Koruması kapalı olabilir; ayrıntı için günlüğü kontrol edin).",
                false,
                !result.Success);
        }, "Geri Yükleme Noktası");

        private void BtnTelemetriKapat_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            const string tweakId = "quick.telemetry";
            DurumGuncelle("Telemetri ilkesi ve DiagTrack hizmeti ayarlanıyor...", true);
            TweakBackupStore.CaptureIfNotBackedUp(tweakId, s =>
            {
                TweakBackupStore.CaptureRegistryValue(s, "HKLM", @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry");
                TweakBackupStore.CaptureService(s, "DiagTrack");
            });

            bool reg = RegistryHelper.SetValue("HKLM", @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry", 0, RegistryValueKind.DWord);
            bool svc = await SystemCommandRunner.ConfigureServiceAsync("DiagTrack", startType: 4, stopService: true);
            DurumGuncelle(
                reg && svc
                    ? "Telemetri ilkesi ayarlandı ve DiagTrack devre dışı bırakıldı (etki Windows sürümüne bağlıdır)."
                    : "Telemetri ilkesi veya DiagTrack hizmeti ayarlanamadı.",
                false,
                !reg || !svc);
        }, "Telemetri");

        private void BtnTelemetriGeriAl_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            const string tweakId = "quick.telemetry";
            DurumGuncelle("Telemetri ayarları geri yükleniyor...", true);
            if (TweakBackupStore.TryGetBackup(tweakId, out TweakSnapshot? snapshot) && snapshot != null)
            {
                bool reg = TweakBackupStore.RestoreRegistryAndKeys(snapshot);
                bool svc = await TweakBackupStore.RestoreServicesAsync(snapshot);
                if (reg && svc) TweakBackupStore.RemoveBackup(tweakId);
                DurumGuncelle(
                    reg && svc ? "Telemetri ve DiagTrack önceki yedeğe döndürüldü." : "Telemetri geri yükleme kısmen başarısız oldu.",
                    false,
                    !reg || !svc);
                return;
            }

            bool fallbackReg = RegistryHelper.DeleteValue("HKLM", @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry");
            bool fallbackSvc = await SystemCommandRunner.ConfigureServiceAsync("DiagTrack", startType: 2, startService: true);
            DurumGuncelle(
                fallbackReg && fallbackSvc
                    ? "Yedek bulunamadı; telemetri ilkesi kaldırıldı ve DiagTrack otomatik başlatmaya ayarlandı."
                    : "Telemetri varsayılanlara döndürülemedi.",
                false,
                !fallbackReg || !fallbackSvc);
        }, "Telemetri Geri Al");

        private void BtnBingKapat_Click(object sender, RoutedEventArgs e)
        {
            const string tweakId = "quick.bing_search";
            TweakBackupStore.CaptureIfNotBackedUp(tweakId, s =>
            {
                TweakBackupStore.CaptureRegistryValue(s, "HKCU", @"Software\Microsoft\Windows\CurrentVersion\Search", "BingSearchEnabled");
                TweakBackupStore.CaptureRegistryValue(s, "HKCU", @"Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions");
            });

            bool a = RegistryHelper.SetValue("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Search", "BingSearchEnabled", 0, RegistryValueKind.DWord);
            bool b = RegistryHelper.SetValue("HKCU", @"Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions", 1, RegistryValueKind.DWord);
            DurumGuncelle(a && b ? "Bing arama ayarları kapatıldı." : "Bing arama ayarlarından biri yazılamadı.", false, !a || !b);
        }

        private void BtnBingGeriAl_Click(object sender, RoutedEventArgs e) =>
            RestoreRegistryOnly("quick.bing_search", "Bing arama ayarları", () =>
                RegistryHelper.DeleteValue("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Search", "BingSearchEnabled") &&
                RegistryHelper.DeleteValue("HKCU", @"Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions"));

        private void BtnCortanaKapat_Click(object sender, RoutedEventArgs e) =>
            ApplySingleDword("quick.cortana", "HKLM", @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "AllowCortana", 0,
                "Cortana ilkesi devre dışı bırakıldı.", "Cortana ilkesi yazılamadı.");

        private void BtnCortanaGeriAl_Click(object sender, RoutedEventArgs e) =>
            RestoreRegistryOnly("quick.cortana", "Cortana ilkesi", () =>
                RegistryHelper.DeleteValue("HKLM", @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "AllowCortana"));

        private void BtnAdIdKapat_Click(object sender, RoutedEventArgs e) =>
            ApplySingleDword("quick.ad_id", "HKCU", @"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo", "Enabled", 0,
                "Reklam kimliği (Ad ID) kapatıldı.", "Reklam kimliği ayarı yazılamadı.");

        private void BtnAdIdGeriAl_Click(object sender, RoutedEventArgs e) =>
            RestoreRegistryOnly("quick.ad_id", "Reklam kimliği (Ad ID)", () =>
                RegistryHelper.DeleteValue("HKCU", @"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo", "Enabled"));

        private void BtnWERKapat_Click(object sender, RoutedEventArgs e) =>
            ApplySingleDword("quick.wer", "HKLM", @"SOFTWARE\Policies\Microsoft\Windows\Windows Error Reporting", "Disabled", 1,
                "Windows Hata Bildirimi (WER) kapatıldı.", "WER ayarı yazılamadı.");

        private void BtnWERGeriAl_Click(object sender, RoutedEventArgs e) =>
            RestoreRegistryOnly("quick.wer", "Windows Hata Bildirimi (WER)", () =>
                RegistryHelper.DeleteValue("HKLM", @"SOFTWARE\Policies\Microsoft\Windows\Windows Error Reporting", "Disabled"));

        private void BtnKonumKapat_Click(object sender, RoutedEventArgs e) =>
            ApplySingleDword("quick.location", "HKLM", @"SOFTWARE\Policies\Microsoft\Windows\LocationAndSensors", "DisableLocation", 1,
                "Windows konum ilkesi kapatıldı.", "Konum ilkesi yazılamadı.");

        private void BtnKonumGeriAl_Click(object sender, RoutedEventArgs e) =>
            RestoreRegistryOnly("quick.location", "Windows konum ilkesi", () =>
                RegistryHelper.DeleteValue("HKLM", @"SOFTWARE\Policies\Microsoft\Windows\LocationAndSensors", "DisableLocation"));

        private void BtnUpdateKapat_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            if (MessageBox.Show(
                    "Windows Update'i kapatmak güvenlik yamalarını, sürücüleri, Microsoft Store ve bazı yazılım kurulumlarını etkiler. " +
                    "Yalnızca geçici ihtiyaçlarda kullanın. Devam edilsin mi?",
                    "Güvenlik Uyarısı - Windows Update",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;

            const string tweakId = "quick.windows_update";
            DurumGuncelle("Windows Update kapatılıyor...", true);
            TweakBackupStore.CaptureIfNotBackedUp(tweakId, s =>
            {
                TweakBackupStore.CaptureRegistryValue(s, "HKLM", @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU", "NoAutoUpdate");
                TweakBackupStore.CaptureService(s, "wuauserv");
            });

            bool reg = RegistryHelper.SetValue("HKLM", @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU", "NoAutoUpdate", 1, RegistryValueKind.DWord);
            bool svc = await SystemCommandRunner.ConfigureServiceAsync("wuauserv", startType: 4, stopService: true);
            DurumGuncelle(
                reg && svc
                    ? "Windows Update başlangıcı kapatıldı. İşiniz bitince geri almanız önerilir."
                    : "Windows Update ilkesi veya wuauserv hizmeti değiştirilemedi.",
                false,
                !reg || !svc);
        }, "Windows Update");

        private void BtnUpdateGeriAl_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            const string tweakId = "quick.windows_update";
            DurumGuncelle("Windows Update geri yükleniyor...", true);
            if (TweakBackupStore.TryGetBackup(tweakId, out TweakSnapshot? snapshot) && snapshot != null)
            {
                bool reg = TweakBackupStore.RestoreRegistryAndKeys(snapshot);
                bool svc = await TweakBackupStore.RestoreServicesAsync(snapshot);
                if (reg && svc) TweakBackupStore.RemoveBackup(tweakId);
                DurumGuncelle(
                    reg && svc ? "Windows Update önceki yedeğe döndürüldü." : "Windows Update geri yükleme kısmen başarısız oldu.",
                    false,
                    !reg || !svc);
                return;
            }

            bool fallbackReg = RegistryHelper.DeleteValue("HKLM", @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU", "NoAutoUpdate");
            bool fallbackSvc = await SystemCommandRunner.ConfigureServiceAsync("wuauserv", startType: 3, startService: true);
            DurumGuncelle(
                fallbackReg && fallbackSvc
                    ? "Yedek bulunamadı; Update ilkesi kaldırıldı ve wuauserv elle başlatmaya ayarlandı."
                    : "Windows Update geri alınamadı.",
                false,
                !fallbackReg || !fallbackSvc);
        }, "Windows Update Geri Al");

        private void BtnClassicNotepad_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(
                "Windows 11'de klasik Not Defteri'ni sistemden zorla geri getirmenin güvenilir ve her sürümde çalışan bir yolu yoktur. " +
                "Riskli IFEO Debugger değişiklikleri bu araçta kullanılmaz. Alternatif olarak Cephanelik'ten Notepad++ kurabilirsiniz.",
                "Klasik Not Defteri Hakkında",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            DurumGuncelle("Klasik Not Defteri için sistem değişikliği yapılmadı (bilgilendirme).", false);
        }

        private void BtnClassicNotepadGeriAl_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                using var process = Process.Start(new ProcessStartInfo("ms-windows-store://pdp/?productid=9MSMLRH6LZF3")
                {
                    UseShellExecute = true
                });
                DurumGuncelle("Modern Not Defteri'nin Microsoft Store sayfası açıldı.", false);
            }
            catch (Exception ex)
            {
                AppLogger.Error("Microsoft Store açılamadı.", ex);
                DurumGuncelle("Microsoft Store açılamadı. Not Defteri'ni Mağaza'dan elle yükleyin.", false, true);
            }
        }

        private void BtnEdgeSil_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            if (MessageBox.Show(
                    "Microsoft Edge kaldırma işlemi WebView2, oturum açma ve bazı Windows özelliklerini bozabilir. " +
                    "Uygulama içi Geri Al yoktur; önce geri yükleme noktası oluşturmanız önerilir. " +
                    "Başarı Windows sürümü ve bölgesel politikalara bağlıdır. Devam edilsin mi?",
                    "Microsoft Edge Kaldırma Uyarısı",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;

            DurumGuncelle("Microsoft Edge kurulum aracı aranıyor...", true);
            string? setupExe = FindLatestEdgeSetupExe();
            if (setupExe == null)
            {
                DurumGuncelle("Microsoft Edge kaldırıcı (setup.exe) bulunamadı. Edge zaten kaldırılmış olabilir.", false, true);
                return;
            }

            DurumGuncelle("Edge kaldırma komutu çalıştırılıyor...", true);
            CommandResult result = await SystemCommandRunner.RunProcessAsync(
                setupExe,
                "--uninstall --system-level --verbose-logging --force-uninstall");
            DurumGuncelle(
                result.Success
                    ? "Edge kaldırma komutu tamamlandı. Ayarlar > Uygulamalar'dan sonucu doğrulayın."
                    : $"Edge kaldırma komutu başarısız oldu (çıkış kodu: {result.ExitCode}). Bölgesel/politika kısıtı olabilir.",
                false,
                !result.Success);
        }, "Edge Kaldırma");

        private void BtnExplorerYenile_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            DurumGuncelle("Windows Gezgini yeniden başlatılıyor...", true);
            foreach (Process proc in Process.GetProcessesByName("explorer"))
            {
                using (proc)
                {
                    try
                    {
                        proc.Kill();
                        proc.WaitForExit(3000);
                    }
                    catch (Exception ex)
                    {
                        AppLogger.Warn($"explorer.exe sonlandırma uyarısı: {ex.Message}");
                    }
                }
            }

            await Task.Delay(400);
            if (Process.GetProcessesByName("explorer").Length == 0)
            {
                using var started = Process.Start(new ProcessStartInfo("explorer.exe") { UseShellExecute = true });
            }

            DurumGuncelle("Windows Gezgini yeniden başlatıldı.", false);
        }, "Explorer Yenileme");

        // =========================================================
        // 2. PERFORMANS VE AĞ SEÇENEKLERİ (YEDEKLEMELİ VE GERİ ALINABİLİR)
        // =========================================================
        private void BtnUltimatePower_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            const string tweakId = "perf.ultimate_power";
            DurumGuncelle("Nihai Performans güç planı hazırlanıyor...", true);

            CommandResult active = await SystemCommandRunner.RunProcessAsync("powercfg.exe", "/getactivescheme");
            if (active.Success)
            {
                Match m = GuidRegex.Match(active.StdOut);
                if (m.Success)
                {
                    TweakBackupStore.CaptureIfNotBackedUp(tweakId, s =>
                        s.Metadata["PreviousSchemeGuid"] = m.Value);
                }
            }

            CommandResult list = await SystemCommandRunner.RunProcessAsync("powercfg.exe", "/list");
            bool exists = list.Success && list.StdOut.Contains(UltimatePowerTargetGuid, StringComparison.OrdinalIgnoreCase);

            bool created = exists;
            if (!exists)
            {
                CommandResult dup = await SystemCommandRunner.RunProcessAsync(
                    "powercfg.exe", $"/duplicatescheme {UltimatePowerSourceGuid} {UltimatePowerTargetGuid}");
                created = dup.Success;
            }

            bool activated = created &&
                (await SystemCommandRunner.RunProcessAsync("powercfg.exe", $"/setactive {UltimatePowerTargetGuid}")).Success;

            DurumGuncelle(
                activated
                    ? "Nihai Performans güç planı etkinleştirildi (dizüstünde pil tüketimi artabilir)."
                    : "Nihai Performans güç planı oluşturulamadı veya etkinleştirilemedi.",
                false,
                !activated);
        }, "Nihai Performans");

        private void BtnUltimatePowerGeriAl_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            const string tweakId = "perf.ultimate_power";
            string targetGuid = BalancedPowerSchemeGuid;
            bool hadBackup = false;

            if (TweakBackupStore.TryGetBackup(tweakId, out TweakSnapshot? snapshot) &&
                snapshot != null &&
                snapshot.Metadata.TryGetValue("PreviousSchemeGuid", out string? savedGuid) &&
                GuidRegex.IsMatch(savedGuid))
            {
                targetGuid = savedGuid;
                hadBackup = true;
            }

            CommandResult result = await SystemCommandRunner.RunProcessAsync("powercfg.exe", $"/setactive {targetGuid}");
            if (result.Success && hadBackup)
                TweakBackupStore.RemoveBackup(tweakId);

            DurumGuncelle(
                result.Success
                    ? (hadBackup ? "Önceki güç planı geri yüklendi." : "Yedek bulunamadı; Dengeli güç planı etkinleştirildi.")
                    : "Güç planı geri yüklenemedi.",
                false,
                !result.Success);
        }, "Güç Planı Geri Al");

        private void BtnVBS_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            if (MessageBox.Show(
                    "VBS ve hiper yönetici ayarlarını değiştirmek WSL2, Hyper-V, Windows Sandbox, sanal makineler ve Bellek Bütünlüğü'nü etkiler. " +
                    "Güvenlik özellikleri zayıflayabilir ve yeniden başlatma gerekir. Devam edilsin mi?",
                    "Sanal Makine ve Güvenlik Uyarısı",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;

            const string tweakId = "perf.vbs_hypervisor";
            DurumGuncelle("VBS ve Hypervisor ayarları yedeklenip uygulanıyor...", true);

            CommandResult bcdEnum = await SystemCommandRunner.RunProcessAsync("bcdedit.exe", "/enum {current}");
            string previousLaunch = "__MISSING__";
            if (bcdEnum.Success)
            {
                Match m = HypervisorRegex.Match(bcdEnum.StdOut);
                if (m.Success)
                    previousLaunch = m.Groups[1].Value;
            }

            TweakBackupStore.CaptureIfNotBackedUp(tweakId, s =>
            {
                TweakBackupStore.CaptureRegistryValue(s, "HKLM", @"SYSTEM\CurrentControlSet\Control\DeviceGuard", "EnableVirtualizationBasedSecurity");
                s.Metadata["HypervisorLaunchType"] = previousLaunch;
            });

            CommandResult bcdSet = await SystemCommandRunner.RunProcessAsync("bcdedit.exe", "/set {current} hypervisorlaunchtype off");
            bool reg = RegistryHelper.SetValue("HKLM", @"SYSTEM\CurrentControlSet\Control\DeviceGuard", "EnableVirtualizationBasedSecurity", 0, RegistryValueKind.DWord);
            DurumGuncelle(
                bcdSet.Success && reg
                    ? "Hypervisor ve VBS kapatıldı; değişiklikler yeniden başlatma sonrası geçerli olur."
                    : "VBS veya Hypervisor ayarlarından biri değiştirilemedi.",
                false,
                !bcdSet.Success || !reg);
        }, "VBS Kapatma");

        private void BtnVBSGeriAl_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            const string tweakId = "perf.vbs_hypervisor";
            DurumGuncelle("VBS ve Hypervisor ayarları geri yükleniyor...", true);

            if (TweakBackupStore.TryGetBackup(tweakId, out TweakSnapshot? snapshot) && snapshot != null)
            {
                bool reg = TweakBackupStore.RestoreRegistryAndKeys(snapshot);
                bool bcdOk = true;
                if (snapshot.Metadata.TryGetValue("HypervisorLaunchType", out string? launchType))
                {
                    if (launchType == "__MISSING__")
                    {
                        CommandResult del = await SystemCommandRunner.RunProcessAsync(
                            "bcdedit.exe", "/deletevalue {current} hypervisorlaunchtype", new[] { 0, 1 });
                        bcdOk = del.Success;
                    }
                    else if (Regex.IsMatch(launchType, "^(Auto|Off|On)$", RegexOptions.IgnoreCase))
                    {
                        bcdOk = (await SystemCommandRunner.RunProcessAsync(
                            "bcdedit.exe", $"/set {{current}} hypervisorlaunchtype {launchType}")).Success;
                    }
                }

                if (reg && bcdOk) TweakBackupStore.RemoveBackup(tweakId);
                DurumGuncelle(
                    reg && bcdOk
                        ? "VBS ve Hypervisor önceki yedeğe döndürüldü; yeniden başlatma gerekir."
                        : "VBS geri yükleme kısmen başarısız oldu.",
                    false,
                    !reg || !bcdOk);
                return;
            }

            bool fallbackReg = RegistryHelper.DeleteValue("HKLM", @"SYSTEM\CurrentControlSet\Control\DeviceGuard", "EnableVirtualizationBasedSecurity");
            bool fallbackBcd = (await SystemCommandRunner.RunProcessAsync("bcdedit.exe", "/set {current} hypervisorlaunchtype auto")).Success;
            DurumGuncelle(
                fallbackReg && fallbackBcd
                    ? "Yedek bulunamadı; VBS ilkesi temizlendi ve hypervisorlaunchtype 'auto' yapıldı (yeniden başlatma gerekir)."
                    : "VBS varsayılanlara döndürülemedi.",
                false,
                !fallbackReg || !fallbackBcd);
        }, "VBS Geri Al");

        private void BtnXboxDVR_Click(object sender, RoutedEventArgs e)
        {
            const string tweakId = "perf.xbox_dvr";
            TweakBackupStore.CaptureIfNotBackedUp(tweakId, s =>
            {
                TweakBackupStore.CaptureRegistryValue(s, "HKCU", @"System\GameConfigStore", "GameDVR_Enabled");
                TweakBackupStore.CaptureRegistryValue(s, "HKLM", @"SOFTWARE\Policies\Microsoft\Windows\GameDVR", "AllowGameDVR");
            });

            bool a = RegistryHelper.SetValue("HKCU", @"System\GameConfigStore", "GameDVR_Enabled", 0, RegistryValueKind.DWord);
            bool b = RegistryHelper.SetValue("HKLM", @"SOFTWARE\Policies\Microsoft\Windows\GameDVR", "AllowGameDVR", 0, RegistryValueKind.DWord);
            DurumGuncelle(a && b ? "Xbox Game DVR kayıt defteri ayarları kapatıldı." : "Xbox Game DVR ayarları yazılamadı.", false, !a || !b);
        }

        private void BtnXboxDVRGeriAl_Click(object sender, RoutedEventArgs e) =>
            RestoreRegistryOnly("perf.xbox_dvr", "Xbox Game DVR", () =>
                RegistryHelper.DeleteValue("HKCU", @"System\GameConfigStore", "GameDVR_Enabled") &&
                RegistryHelper.DeleteValue("HKLM", @"SOFTWARE\Policies\Microsoft\Windows\GameDVR", "AllowGameDVR"));

        private void BtnHibernate_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            const string tweakId = "perf.hibernate";
            DurumGuncelle("Hazırda bekletme (Hibernate) kapatılıyor...", true);
            TweakBackupStore.CaptureIfNotBackedUp(tweakId, s =>
                TweakBackupStore.CaptureRegistryValue(s, "HKLM", @"SYSTEM\CurrentControlSet\Control\Power", "HibernateEnabled"));

            CommandResult result = await SystemCommandRunner.RunProcessAsync("powercfg.exe", "-h off");
            DurumGuncelle(
                result.Success ? "Hibernate kapatıldı." : "Hibernate kapatılamadı (sistem izin vermedi).",
                false,
                !result.Success);
        }, "Hibernate Kapatma");

        private void BtnHibernateGeriAl_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            const string tweakId = "perf.hibernate";
            DurumGuncelle("Hazırda bekletme (Hibernate) geri yükleniyor...", true);
            bool shouldEnable = true;
            TweakSnapshot? snapshot = null;

            if (TweakBackupStore.TryGetBackup(tweakId, out snapshot) && snapshot != null)
            {
                RegistryValueSnapshot? val = snapshot.RegistryValues.FirstOrDefault(v =>
                    string.Equals(v.ValueName, "HibernateEnabled", StringComparison.OrdinalIgnoreCase));
                if (val != null && val.Existed && val.SerializedValue == "0")
                    shouldEnable = false;
            }

            CommandResult powerResult = await SystemCommandRunner.RunProcessAsync("powercfg.exe", shouldEnable ? "-h on" : "-h off");
            bool regOk = snapshot == null || TweakBackupStore.RestoreRegistryAndKeys(snapshot);
            if (powerResult.Success && regOk && snapshot != null)
                TweakBackupStore.RemoveBackup(tweakId);

            DurumGuncelle(
                powerResult.Success && regOk
                    ? (shouldEnable ? "Hibernate yeniden etkinleştirildi." : "Önceki yedeğe göre Hibernate kapalı bırakıldı.")
                    : "Hibernate geri yüklenemedi.",
                false,
                !powerResult.Success || !regOk);
        }, "Hibernate Geri Al");

        private void BtnMouseAccel_Click(object sender, RoutedEventArgs e)
        {
            const string tweakId = "perf.mouse_accel";
            TweakBackupStore.CaptureIfNotBackedUp(tweakId, s =>
            {
                TweakBackupStore.CaptureRegistryValue(s, "HKCU", @"Control Panel\Mouse", "MouseSpeed");
                TweakBackupStore.CaptureRegistryValue(s, "HKCU", @"Control Panel\Mouse", "MouseThreshold1");
                TweakBackupStore.CaptureRegistryValue(s, "HKCU", @"Control Panel\Mouse", "MouseThreshold2");
            });

            bool a = RegistryHelper.SetValue("HKCU", @"Control Panel\Mouse", "MouseSpeed", "0", RegistryValueKind.String);
            bool b = RegistryHelper.SetValue("HKCU", @"Control Panel\Mouse", "MouseThreshold1", "0", RegistryValueKind.String);
            bool c = RegistryHelper.SetValue("HKCU", @"Control Panel\Mouse", "MouseThreshold2", "0", RegistryValueKind.String);
            DurumGuncelle(a && b && c ? "Fare ivmesi kapatıldı." : "Fare ivmesi ayarları yazılamadı.", false, !(a && b && c));
        }

        private void BtnMouseAccelGeriAl_Click(object sender, RoutedEventArgs e) =>
            RestoreRegistryOnly("perf.mouse_accel", "Fare ivmesi", () =>
                RegistryHelper.SetValue("HKCU", @"Control Panel\Mouse", "MouseSpeed", "1", RegistryValueKind.String) &&
                RegistryHelper.SetValue("HKCU", @"Control Panel\Mouse", "MouseThreshold1", "6", RegistryValueKind.String) &&
                RegistryHelper.SetValue("HKCU", @"Control Panel\Mouse", "MouseThreshold2", "10", RegistryValueKind.String));

        private void BtnStickyKeys_Click(object sender, RoutedEventArgs e)
        {
            const string tweakId = "perf.sticky_keys";
            TweakBackupStore.CaptureIfNotBackedUp(tweakId, s =>
            {
                TweakBackupStore.CaptureRegistryValue(s, "HKCU", @"Control Panel\Accessibility\StickyKeys", "Flags");
                TweakBackupStore.CaptureRegistryValue(s, "HKCU", @"Control Panel\Accessibility\Keyboard Response", "Flags");
                TweakBackupStore.CaptureRegistryValue(s, "HKCU", @"Control Panel\Accessibility\ToggleKeys", "Flags");
            });

            bool a = RegistryHelper.SetValue("HKCU", @"Control Panel\Accessibility\StickyKeys", "Flags", "506", RegistryValueKind.String);
            bool b = RegistryHelper.SetValue("HKCU", @"Control Panel\Accessibility\Keyboard Response", "Flags", "122", RegistryValueKind.String);
            bool c = RegistryHelper.SetValue("HKCU", @"Control Panel\Accessibility\ToggleKeys", "Flags", "58", RegistryValueKind.String);
            DurumGuncelle(a && b && c ? "Yapışkan Tuşlar ve erişilebilirlik kısayolları kapatıldı." : "Erişilebilirlik kısayolu ayarları yazılamadı.", false, !(a && b && c));
        }

        private void BtnStickyKeysGeriAl_Click(object sender, RoutedEventArgs e) =>
            RestoreRegistryOnly("perf.sticky_keys", "Yapışkan Tuşlar", () =>
                RegistryHelper.SetValue("HKCU", @"Control Panel\Accessibility\StickyKeys", "Flags", "510", RegistryValueKind.String) &&
                RegistryHelper.SetValue("HKCU", @"Control Panel\Accessibility\Keyboard Response", "Flags", "126", RegistryValueKind.String) &&
                RegistryHelper.SetValue("HKCU", @"Control Panel\Accessibility\ToggleKeys", "Flags", "62", RegistryValueKind.String));

        private void BtnFSO_Click(object sender, RoutedEventArgs e)
        {
            const string tweakId = "perf.fso";
            TweakBackupStore.CaptureIfNotBackedUp(tweakId, s =>
            {
                TweakBackupStore.CaptureRegistryValue(s, "HKCU", @"System\GameConfigStore", "GameDVR_FSEBehaviorMode");
                TweakBackupStore.CaptureRegistryValue(s, "HKCU", @"System\GameConfigStore", "GameDVR_HonorUserFSEBehaviorMode");
            });

            bool a = RegistryHelper.SetValue("HKCU", @"System\GameConfigStore", "GameDVR_FSEBehaviorMode", 2, RegistryValueKind.DWord);
            bool b = RegistryHelper.SetValue("HKCU", @"System\GameConfigStore", "GameDVR_HonorUserFSEBehaviorMode", 1, RegistryValueKind.DWord);
            DurumGuncelle(a && b ? "Tam ekran iyileştirmeleri (FSO) ayarları uygulandı." : "Tam ekran iyileştirmeleri (FSO) ayarları yazılamadı.", false, !a || !b);
        }

        private void BtnFSOGeriAl_Click(object sender, RoutedEventArgs e) =>
            RestoreRegistryOnly("perf.fso", "Tam ekran iyileştirmeleri (FSO)", () =>
                RegistryHelper.DeleteValue("HKCU", @"System\GameConfigStore", "GameDVR_FSEBehaviorMode") &&
                RegistryHelper.DeleteValue("HKCU", @"System\GameConfigStore", "GameDVR_HonorUserFSEBehaviorMode"));

        private void BtnSysMain_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            const string tweakId = "perf.sysmain";
            DurumGuncelle("SysMain (Superfetch) durduruluyor...", true);
            TweakBackupStore.CaptureIfNotBackedUp(tweakId, s =>
                TweakBackupStore.CaptureService(s, "SysMain"));

            bool ok = await SystemCommandRunner.ConfigureServiceAsync("SysMain", startType: 4, stopService: true);
            DurumGuncelle(ok ? "SysMain başlangıcı devre dışı bırakıldı." : "SysMain yapılandırılamadı.", false, !ok);
        }, "SysMain");

        private void BtnSysMainGeriAl_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            const string tweakId = "perf.sysmain";
            DurumGuncelle("SysMain geri yükleniyor...", true);
            if (TweakBackupStore.TryGetBackup(tweakId, out TweakSnapshot? snapshot) && snapshot != null)
            {
                bool ok = await TweakBackupStore.RestoreServicesAsync(snapshot);
                if (ok) TweakBackupStore.RemoveBackup(tweakId);
                DurumGuncelle(ok ? "SysMain önceki yedeğe döndürüldü." : "SysMain geri yüklenemedi.", false, !ok);
                return;
            }

            bool fallback = await SystemCommandRunner.ConfigureServiceAsync("SysMain", startType: 2, startService: true);
            DurumGuncelle(
                fallback ? "Yedek bulunamadı; SysMain otomatik başlatmaya ayarlandı." : "SysMain geri yüklenemedi.",
                false,
                !fallback);
        }, "SysMain Geri Al");

        private void BtnNetThrottling_Click(object sender, RoutedEventArgs e) =>
            ApplySingleDword(
                "perf.net_throttling",
                "HKLM",
                @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile",
                "NetworkThrottlingIndex",
                unchecked((int)0xFFFFFFFF),
                "NetworkThrottlingIndex değeri ayarlandı.",
                "NetworkThrottlingIndex değeri yazılamadı.");

        private void BtnNetThrottlingGeriAl_Click(object sender, RoutedEventArgs e) =>
            RestoreRegistryOnly("perf.net_throttling", "NetworkThrottlingIndex", () =>
                RegistryHelper.SetValue(
                    "HKLM",
                    @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile",
                    "NetworkThrottlingIndex",
                    10,
                    RegistryValueKind.DWord));

        private void BtnDNS_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            const string tweakId = "perf.dns_cloudflare";
            DurumGuncelle("Etkin ağ bağdaştırıcıları yedeklenip Cloudflare DNS uygulanıyor...", true);

            CommandResult listResult = await SystemCommandRunner.RunPowerShellAsync(
                "Get-NetAdapter | Where-Object { $_.Status -eq 'Up' } | Select-Object -ExpandProperty InterfaceGuid");

            if (!listResult.Success || string.IsNullOrWhiteSpace(listResult.StdOut))
            {
                DurumGuncelle("Etkin ağ bağdaştırıcısı bulunamadı.", false, true);
                return;
            }

            var adapterStates = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string rawGuid in listResult.StdOut.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string guid = rawGuid.Trim();
                if (!Guid.TryParse(guid, out _))
                    continue;

                string ifaceKey = $@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\{guid}";
                string prior = "dhcp";
                if (RegistryHelper.TryReadValue("HKLM", ifaceKey, "NameServer", out object? nsObj, out _) &&
                    nsObj is string nsStr &&
                    !string.IsNullOrWhiteSpace(nsStr))
                {
                    prior = nsStr.Trim();
                }

                adapterStates[guid] = prior;
            }

            if (adapterStates.Count > 0)
            {
                TweakBackupStore.CaptureIfNotBackedUp(tweakId, s =>
                    s.Metadata["Adapters"] = JsonSerializer.Serialize(adapterStates));
            }

            CommandResult setResult = await SystemCommandRunner.RunPowerShellAsync(
                "Get-NetAdapter | Where-Object { $_.Status -eq 'Up' } | Set-DnsClientServerAddress -ServerAddresses '1.1.1.1','1.0.0.1'");

            DurumGuncelle(
                setResult.Success
                    ? "Etkin ağ bağdaştırıcılarına Cloudflare DNS (1.1.1.1 / 1.0.0.1) uygulandı."
                    : "DNS ayarları uygulanamadı.",
                false,
                !setResult.Success);
        }, "Cloudflare DNS");

        private void BtnDNSGeriAl_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            const string tweakId = "perf.dns_cloudflare";
            if (!TweakBackupStore.TryGetBackup(tweakId, out TweakSnapshot? snapshot) ||
                snapshot == null ||
                !snapshot.Metadata.TryGetValue("Adapters", out string? json))
            {
                if (MessageBox.Show(
                        "Önceki DNS yedeği bulunamadı. Etkin ağ bağdaştırıcılarını otomatik DNS (DHCP) ayarına sıfırlamak ister misiniz?",
                        "DNS Geri Al",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Question) != MessageBoxResult.Yes)
                    return;

                DurumGuncelle("DNS otomatik (DHCP) ayarına sıfırlanıyor...", true);
                CommandResult reset = await SystemCommandRunner.RunPowerShellAsync(
                    "Get-NetAdapter | Where-Object { $_.Status -eq 'Up' } | Set-DnsClientServerAddress -ResetServerAddresses");
                DurumGuncelle(
                    reset.Success ? "Etkin bağdaştırıcılar otomatik DNS (DHCP) ayarına sıfırlandı." : "DNS sıfırlanamadı.",
                    false,
                    !reset.Success);
                return;
            }

            var adapterStates = JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? new();
            DurumGuncelle("Önceki DNS ayarları geri yükleniyor...", true);

            bool allOk = true;
            foreach (KeyValuePair<string, string> entry in adapterStates)
            {
                if (!Guid.TryParse(entry.Key, out Guid parsedGuid))
                    continue;

                string guidText = parsedGuid.ToString("B");
                string script;
                if (string.Equals(entry.Value, "dhcp", StringComparison.OrdinalIgnoreCase))
                {
                    script = $"$a = Get-NetAdapter | Where-Object {{ $_.InterfaceGuid -eq '{guidText}' }}; if ($a) {{ Set-DnsClientServerAddress -InterfaceIndex $a.ifIndex -ResetServerAddresses }}";
                }
                else
                {
                    string[] validIps = entry.Value
                        .Split(new[] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries)
                        .Where(ip => IPAddress.TryParse(ip, out _))
                        .ToArray();

                    if (validIps.Length == 0)
                    {
                        script = $"$a = Get-NetAdapter | Where-Object {{ $_.InterfaceGuid -eq '{guidText}' }}; if ($a) {{ Set-DnsClientServerAddress -InterfaceIndex $a.ifIndex -ResetServerAddresses }}";
                    }
                    else
                    {
                        string ipList = string.Join(",", validIps.Select(ip => $"'{ip}'"));
                        script = $"$a = Get-NetAdapter | Where-Object {{ $_.InterfaceGuid -eq '{guidText}' }}; if ($a) {{ Set-DnsClientServerAddress -InterfaceIndex $a.ifIndex -ServerAddresses {ipList} }}";
                    }
                }

                CommandResult r = await SystemCommandRunner.RunPowerShellAsync(script);
                if (!r.Success) allOk = false;
            }

            if (allOk) TweakBackupStore.RemoveBackup(tweakId);
            DurumGuncelle(
                allOk ? "Önceki DNS ayarları geri yüklendi." : "Bazı ağ bağdaştırıcılarının DNS ayarı geri yüklenemedi.",
                false,
                !allOk);
        }, "DNS Geri Al");

        private void BtnSMBv1_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            DurumGuncelle("SMBv1 özelliği kapatılıyor (DISM)...", true);
            CommandResult result = await SystemCommandRunner.RunDismAsync(
                "/online /Disable-Feature /FeatureName:SMB1Protocol /Quiet /NoRestart");
            DurumGuncelle(
                result.Success
                    ? (result.RebootRequired
                        ? "SMBv1 kapatıldı (tam uygulanması için yeniden başlatma gerekiyor)."
                        : "SMBv1 özelliği devre dışı bırakıldı.")
                    : $"DISM işlemi başarısız oldu (çıkış kodu: {result.ExitCode}).",
                false,
                !result.Success);
        }, "SMBv1");

        private void BtnWin11Menu_Click(object sender, RoutedEventArgs e)
        {
            const string tweakId = "perf.win11_classic_menu";
            TweakBackupStore.CaptureIfNotBackedUp(tweakId, s =>
                TweakBackupStore.CaptureKeyPresence(s, "HKCU", Win11ClassicMenuClsidPath));

            bool ok = RegistryHelper.SetValue("HKCU", Win11ClassicMenuInprocPath, string.Empty, string.Empty, RegistryValueKind.String);
            DurumGuncelle(
                ok ? "Windows 11 klasik sağ tık menüsü etkinleştirildi (Explorer'ı yenileyin)." : "Klasik sağ tık menüsü ayarı yazılamadı.",
                false,
                !ok);
        }

        private void BtnWin11MenuGeriAl_Click(object sender, RoutedEventArgs e)
        {
            const string tweakId = "perf.win11_classic_menu";
            bool ok;
            if (TweakBackupStore.TryGetBackup(tweakId, out TweakSnapshot? snapshot) && snapshot != null)
            {
                ok = TweakBackupStore.RestoreRegistryAndKeys(snapshot);
                if (ok) TweakBackupStore.RemoveBackup(tweakId);
            }
            else
            {
                ok = RegistryHelper.DeleteSubKeyTree("HKCU", Win11ClassicMenuClsidPath);
            }

            DurumGuncelle(
                ok ? "Modern Windows 11 sağ tık menüsü geri yüklendi (Explorer'ı yenileyin)." : "Klasik sağ tık menüsü geri alınamadı.",
                false,
                !ok);
        }

        private void BtnShowHidden_Click(object sender, RoutedEventArgs e)
        {
            const string tweakId = "perf.show_hidden";
            TweakBackupStore.CaptureIfNotBackedUp(tweakId, s =>
            {
                TweakBackupStore.CaptureRegistryValue(s, "HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Hidden");
                TweakBackupStore.CaptureRegistryValue(s, "HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "HideFileExt");
            });

            bool a = RegistryHelper.SetValue("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Hidden", 1, RegistryValueKind.DWord);
            bool b = RegistryHelper.SetValue("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "HideFileExt", 0, RegistryValueKind.DWord);
            DurumGuncelle(
                a && b ? "Gizli dosyalar ve dosya uzantıları görünür yapıldı." : "Explorer görünüm ayarları yazılamadı.",
                false,
                !a || !b);
        }

        private void BtnShowHiddenGeriAl_Click(object sender, RoutedEventArgs e) =>
            RestoreRegistryOnly("perf.show_hidden", "Gizli dosya ve uzantı ayarları", () =>
                RegistryHelper.SetValue("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Hidden", 2, RegistryValueKind.DWord) &&
                RegistryHelper.SetValue("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "HideFileExt", 1, RegistryValueKind.DWord));

        private void BtnUwpBloat_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            if (MessageBox.Show(
                    "Eşleşen Bing, People, Solitaire ve Zune UWP uygulama paketleri mevcut kullanıcıdan kaldırılacak. " +
                    "Uygulama içi Geri Al yoktur; geri getirmek için Microsoft Store veya Geri Yükleme Noktası gerekir. Devam edilsin mi?",
                    "UWP Uygulama Kaldırma Onayı",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;

            DurumGuncelle("Seçili UWP paketleri kaldırılıyor...", true);
            const string script =
                "$patterns = @('*bing*', '*people*', '*solitaire*', '*zune*'); " +
                "foreach ($p in $patterns) { Get-AppxPackage $p | Remove-AppxPackage -ErrorAction SilentlyContinue }";
            CommandResult result = await SystemCommandRunner.RunPowerShellAsync(script);
            DurumGuncelle(
                result.Success ? "Seçili UWP paket kaldırma komutları tamamlandı." : "UWP paket kaldırma sırasında hata oluştu.",
                false,
                !result.Success);
        }, "UWP Kaldırma");

        // =========================================================
        // 3. CEPHANELİK (WINGET + DOĞRULANMIŞ HARİCİ ARAÇLAR)
        // =========================================================
        private async Task WingetKurAsync(string packageId)
        {
            if (_packageOpInProgress)
            {
                DurumGuncelle("Başka bir paket kurulumu devam ediyor. Lütfen bekleyin.", true);
                return;
            }

            _packageOpInProgress = true;
            try
            {
                DurumGuncelle($"{packageId} kuruluyor (WinGet)...", true);
                WingetResult result = await SystemCommandRunner.RunWingetInstallAsync(packageId);
                switch (result.Status)
                {
                    case WingetInstallStatus.Installed:
                        DurumGuncelle($"{packageId}: kurulum tamamlandı.", false);
                        break;
                    case WingetInstallStatus.AlreadyUpToDate:
                        DurumGuncelle($"{packageId}: zaten kurulu ve güncel.", false);
                        break;
                    case WingetInstallStatus.NotAvailable:
                        DurumGuncelle("WinGet (App Installer) bulunamadı. Microsoft Store'dan 'Uygulama Yükleyicisi'ni kurun.", false, true);
                        break;
                    default:
                        DurumGuncelle($"{packageId}: kurulum başarısız oldu (kod: {result.ExitCode}). Ayrıntı için günlüğe bakın.", false, true);
                        break;
                }
            }
            finally
            {
                _packageOpInProgress = false;
            }
        }

        private async Task WingetBatchKurAsync(string batchName, string[] packageIds)
        {
            if (_packageOpInProgress)
            {
                DurumGuncelle("Başka bir paket kurulumu devam ediyor. Lütfen bekleyin.", true);
                return;
            }

            _packageOpInProgress = true;
            int okCount = 0;
            int alreadyCount = 0;
            int failCount = 0;
            try
            {
                for (int i = 0; i < packageIds.Length; i++)
                {
                    string id = packageIds[i];
                    DurumGuncelle($"{batchName} ({i + 1}/{packageIds.Length}): {id} işleniyor...", true);
                    WingetResult result = await SystemCommandRunner.RunWingetInstallAsync(id);

                    if (result.Status == WingetInstallStatus.NotAvailable)
                    {
                        DurumGuncelle("WinGet (App Installer) bulunamadı. Kurulum durduruldu.", false, true);
                        return;
                    }

                    if (result.Status == WingetInstallStatus.Installed) okCount++;
                    else if (result.Status == WingetInstallStatus.AlreadyUpToDate) alreadyCount++;
                    else failCount++;
                }

                DurumGuncelle(
                    $"{batchName} tamamlandı: {okCount} kuruldu, {alreadyCount} zaten güncel, {failCount} başarısız.",
                    false,
                    failCount > 0);
            }
            finally
            {
                _packageOpInProgress = false;
            }
        }

        private void BtnTemelPaketKur_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            if (MessageBox.Show(
                    "7-Zip, Notepad++, Everything ve VLC sırayla WinGet ile kurulacak. Devam edilsin mi?",
                    "ChaosBoost Tweaker - Temel Paket",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            await WingetBatchKurAsync("Temel paket", new[]
            {
                "7zip.7zip",
                "Notepad++.Notepad++",
                "voidtools.Everything",
                "VideoLAN.VLC"
            });
        }, "Temel Paket");

        private void BtnVCRedistKur_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(() =>
            WingetBatchKurAsync("VC++ Redistributable", new[]
            {
                "Microsoft.VCRedist.2015+.x64",
                "Microsoft.VCRedist.2015+.x86"
            }), "VC++ Kurulumu");

        private void BtnWinRarKur_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(() => WingetKurAsync("RARLab.WinRAR"), "WinRAR");
        private void Btn7ZipKur_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(() => WingetKurAsync("7zip.7zip"), "7-Zip");
        private void BtnSpotifyKur_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(() => WingetKurAsync("Spotify.Spotify"), "Spotify");
        private void BtnVLCKur_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(() => WingetKurAsync("VideoLAN.VLC"), "VLC");
        private void BtnGitKur_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(() => WingetKurAsync("Git.Git"), "Git");
        private void BtnVSCodeKur_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(() => WingetKurAsync("Microsoft.VisualStudioCode"), "VS Code");
        private void BtnPowerToysKur_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(() => WingetKurAsync("Microsoft.PowerToys"), "PowerToys");
        private void BtnDirectXKur_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(() => WingetKurAsync("Microsoft.DirectX"), "DirectX");
        private void BtnNotepadKur_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(() => WingetKurAsync("Notepad++.Notepad++"), "Notepad++");
        private void BtnEverythingKur_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(() => WingetKurAsync("voidtools.Everything"), "Everything");
        private void BtnSumatraKur_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(() => WingetKurAsync("SumatraPDF.SumatraPDF"), "SumatraPDF");
        private void BtnShareXKur_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(() => WingetKurAsync("ShareX.ShareX"), "ShareX");
        private void BtnImageGlassKur_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(() => WingetKurAsync("ImageGlass.ImageGlass"), "ImageGlass");
        private void BtnDiscordKur_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(() => WingetKurAsync("Discord.Discord"), "Discord");
        private void BtnTelegramKur_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(() => WingetKurAsync("Telegram.TelegramDesktop"), "Telegram");
        private void BtnQbitKur_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(() => WingetKurAsync("qBittorrent.qBittorrent"), "qBittorrent");

        private void BtnSplitWireKur_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            if (_packageOpInProgress)
            {
                DurumGuncelle("Başka bir kurulum devam ediyor. Lütfen bekleyin.", true);
                return;
            }

            ExternalToolSpec spec = ExternalToolsManifest.SplitWireTurkey;
            string prompt =
                $"{spec.DisplayName} v{spec.Version} ({spec.ApproximateSizeLabel}) isteğe bağlı bir üçüncü taraf araçtır (Geliştirici: {spec.Author}).\n\n" +
                "Kurulum dosyası resmi GitHub sürümünden indirilecek, SHA-256 ile doğrulanacak ve sessiz kuruluma gönderilecektir. " +
                "Eşleşmeyen dosya silinir ve çalıştırılmaz.\n\n" +
                "Bu adım DPI yöntemini kendiliğinden açmaz; kurulum sonrası SplitWire arayüzünden siz seçersiniz. Devam edilsin mi?";
            if (MessageBox.Show(prompt, "İsteğe Bağlı Üçüncü Taraf Araç - SplitWire-Turkey", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;

            _packageOpInProgress = true;
            try
            {
                string verifiedPath = await ExternalInstallerService.DownloadAndVerifyAsync(spec, msg => DurumGuncelle(msg, true));
                InstallerRunResult installResult = await ExternalInstallerService.RunInstallerAsync(spec, verifiedPath, msg => DurumGuncelle(msg, true));

                if (installResult.CancelledByUser)
                {
                    DurumGuncelle(installResult.Message, false);
                    return;
                }

                if (!installResult.Succeeded)
                {
                    DurumGuncelle(installResult.Message, false, true);
                    return;
                }

                if (installResult.RebootRequired)
                {
                    DurumGuncelle("SplitWire-Turkey kuruldu. Değişikliklerin tamamlanması için sistemi yeniden başlatın.", false);
                    return;
                }

                string? exePath = ExternalInstallerService.FindSplitWireExecutable();
                if (exePath == null)
                {
                    DurumGuncelle("SplitWire-Turkey kuruldu; çalıştırılabilir konum otomatik bulunamadı. Başlat menüsünden açıp DPI yöntemini seçebilirsiniz.", false);
                    return;
                }

                LaunchResult launch = ExternalInstallerService.LaunchApplication(exePath);
                if (launch.Launched)
                    DurumGuncelle("SplitWire-Turkey kuruldu ve açıldı. DPI yönteminizi uygulama içinden seçin.", false);
                else if (launch.CancelledByUser)
                    DurumGuncelle("SplitWire-Turkey kuruldu; açılış isteği kullanıcı tarafından iptal edildi (UAC).", false);
                else
                    DurumGuncelle($"SplitWire-Turkey kuruldu ancak otomatik açılamadı: {launch.Error}", false, true);
            }
            catch (Exception ex)
            {
                AppLogger.Error("SplitWire-Turkey indirme/kurulum hatası.", ex);
                DurumGuncelle($"SplitWire-Turkey hatası: {ex.Message}", false, true);
            }
            finally
            {
                _packageOpInProgress = false;
            }
        }, "SplitWire-Turkey");

        private void BtnSoundVibeIndir_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            if (_packageOpInProgress)
            {
                DurumGuncelle("Başka bir kurulum devam ediyor. Lütfen bekleyin.", true);
                return;
            }

            ExternalToolSpec spec = ExternalToolsManifest.SoundVibe;
            string prompt =
                $"{spec.DisplayName} v{spec.Version} ({spec.ApproximateSizeLabel}) isteğe bağlı bir eşlikçi projedir (Geliştirici: {spec.Author}).\n\n" +
                "Kurulum dosyası resmi GitHub sürümünden indirilecek, SHA-256 ile doğrulanacak ve kurulum sihirbazı açılacaktır. Devam edilsin mi?";
            if (MessageBox.Show(prompt, "İsteğe Bağlı Araç - SoundVibe", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            _packageOpInProgress = true;
            try
            {
                string verifiedPath = await ExternalInstallerService.DownloadAndVerifyAsync(spec, msg => DurumGuncelle(msg, true));
                InstallerRunResult installResult = await ExternalInstallerService.RunInstallerAsync(spec, verifiedPath, msg => DurumGuncelle(msg, true));
                DurumGuncelle(installResult.Message, false, !installResult.Succeeded && !installResult.CancelledByUser);
            }
            catch (Exception ex)
            {
                AppLogger.Error("SoundVibe indirme/kurulum hatası.", ex);
                DurumGuncelle($"SoundVibe hatası: {ex.Message}", false, true);
            }
            finally
            {
                _packageOpInProgress = false;
            }
        }, "SoundVibe");

        // =========================================================
        // 4. LTSC MODÜLLERİ
        // =========================================================
        private void BtnXboxKur_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(() =>
            WingetBatchKurAsync("Xbox Oyun Hizmetleri", new[] { "9MV0B5HZVK9Z", "9NZKPSTSNW4P" }), "Xbox Hizmetleri");

        private void BtnMsStore_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            DurumGuncelle("Microsoft Store kurulum komutu çalıştırılıyor (wsreset -i)...", true);
            CommandResult result = await SystemCommandRunner.RunProcessAsync("wsreset.exe", "-i");
            DurumGuncelle(
                result.Success
                    ? "Microsoft Store kurulum komutu gönderildi. İşlemin arka planda tamamlanması birkaç dakika sürebilir."
                    : $"Microsoft Store kurulum komutu başarısız oldu (kod: {result.ExitCode}).",
                false,
                !result.Success);
        }, "Microsoft Store");

        private void BtnModernAppsKur_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(() =>
            WingetBatchKurAsync("Modern Windows Araçları", new[] { "9WZDNCRFHVN5", "9MZ95KL8MR0L" }), "Modern Araçlar");

        private void BtnCodecKur_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(() =>
            WingetBatchKurAsync("Medya Çözücüleri", new[] { "9N4WGH0Z6VHQ", "9N4D0MSV0403" }), "Medya Çözücüleri");

        private void BtnClassicPhoto_Click(object sender, RoutedEventArgs e)
        {
            const string tweakId = "ltsc.classic_photo_viewer";
            const string keyPath = @"jpegfile\shell\open\command";
            const string commandValue = @"%SystemRoot%\System32\rundll32.exe ""%ProgramFiles%\Windows Photo Viewer\PhotoViewer.dll"", ImageView_Fullscreen %1";

            TweakBackupStore.CaptureIfNotBackedUp(tweakId, s =>
                TweakBackupStore.CaptureRegistryValue(s, "HKCR", keyPath, string.Empty));

            bool ok = RegistryHelper.SetValue("HKCR", keyPath, string.Empty, commandValue, RegistryValueKind.ExpandString);
            DurumGuncelle(
                ok ? "Klasik Fotoğraf Görüntüleyici ilişkilendirmesi uygulandı; varsayılan uygulamaları kontrol edin." : "Klasik Fotoğraf Görüntüleyici ayarı yazılamadı.",
                false,
                !ok);
        }

        private void BtnClassicPhotoGeriAl_Click(object sender, RoutedEventArgs e) =>
            RestoreRegistryOnly("ltsc.classic_photo_viewer", "Klasik Fotoğraf Görüntüleyici", () =>
                RegistryHelper.DeleteValue("HKCR", @"jpegfile\shell\open\command", string.Empty));

        private void BtnDirectPlay_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            DurumGuncelle("DirectPlay etkinleştiriliyor (DISM)...", true);
            CommandResult result = await SystemCommandRunner.RunDismAsync(
                "/online /Enable-Feature /FeatureName:DirectPlay /All /Quiet /NoRestart");
            DurumGuncelle(
                result.Success
                    ? (result.RebootRequired
                        ? "DirectPlay etkinleştirildi (yeniden başlatma gerekiyor)."
                        : "DirectPlay etkinleştirildi.")
                    : $"DirectPlay etkinleştirilemedi (DISM kodu: {result.ExitCode}).",
                false,
                !result.Success);
        }, "DirectPlay");

        private void BtnNet35_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            DurumGuncelle(".NET Framework 3.5 yükleniyor (DISM)...", true);
            CommandResult result = await SystemCommandRunner.RunDismAsync(
                "/online /Enable-Feature /FeatureName:NetFx3 /All /Quiet /NoRestart");
            DurumGuncelle(
                result.Success
                    ? (result.RebootRequired
                        ? ".NET Framework 3.5 yüklendi (yeniden başlatma gerekiyor)."
                        : ".NET Framework 3.5 yüklendi.")
                    : $".NET Framework 3.5 yüklenemedi (DISM kodu: {result.ExitCode}). İnternet bağlantısını kontrol edin.",
                false,
                !result.Success);
        }, ".NET Framework 3.5");

        // =========================================================
        // 5. YARDIMCI METOTLAR
        // =========================================================
        private void ApplySingleDword(
            string tweakId,
            string hive,
            string subKeyPath,
            string valueName,
            int targetValue,
            string successMessage,
            string errorMessage)
        {
            TweakBackupStore.CaptureIfNotBackedUp(tweakId, s =>
                TweakBackupStore.CaptureRegistryValue(s, hive, subKeyPath, valueName));

            bool ok = RegistryHelper.SetValue(hive, subKeyPath, valueName, targetValue, RegistryValueKind.DWord);
            DurumGuncelle(ok ? successMessage : errorMessage, false, !ok);
        }

        private void RestoreRegistryOnly(string tweakId, string displayName, Func<bool> fallbackAction)
        {
            if (TweakBackupStore.TryGetBackup(tweakId, out TweakSnapshot? snapshot) && snapshot != null)
            {
                bool ok = TweakBackupStore.RestoreRegistryAndKeys(snapshot);
                if (ok) TweakBackupStore.RemoveBackup(tweakId);
                DurumGuncelle(
                    ok ? $"{displayName} önceki yedeğe döndürüldü." : $"{displayName} geri yüklenemedi.",
                    false,
                    !ok);
                return;
            }

            bool fallbackOk = fallbackAction();
            DurumGuncelle(
                fallbackOk
                    ? $"Yedek bulunamadı; {displayName} varsayılan ayara döndürüldü."
                    : $"{displayName} geri alınamadı.",
                false,
                !fallbackOk);
        }

        private static string? FindLatestEdgeSetupExe()
        {
            string[] roots =
            {
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)
            };

            var found = new List<(Version Version, string Path)>();
            foreach (string root in roots)
            {
                if (string.IsNullOrWhiteSpace(root))
                    continue;

                string appDir = Path.Combine(root, "Microsoft", "Edge", "Application");
                if (!Directory.Exists(appDir))
                    continue;

                foreach (string versionDir in Directory.GetDirectories(appDir))
                {
                    string folderName = Path.GetFileName(versionDir);
                    string candidate = Path.Combine(versionDir, "Installer", "setup.exe");
                    if (File.Exists(candidate) && Version.TryParse(folderName, out Version? ver))
                        found.Add((ver, candidate));
                }
            }

            return found.OrderByDescending(f => f.Version).Select(f => f.Path).FirstOrDefault();
        }
    }
}
