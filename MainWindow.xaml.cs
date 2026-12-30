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

        private static readonly Brush ActiveLangBg = new SolidColorBrush(Color.FromArgb(0xCC, 0x3A, 0x8F, 0xD6));
        private static readonly Brush InactiveLangBg = Brushes.Transparent;
        private static readonly Brush ActiveLangFg = Brushes.White;
        private static readonly Brush InactiveLangFg = new SolidColorBrush(Color.FromRgb(0xBB, 0xBB, 0xBB));

        private bool _packageOpInProgress;
        private bool _showingReadyStatus = true;

        public MainWindow()
        {
            InitializeComponent();
            LocalizationManager.LanguageChanged += OnLanguageChanged;
            Closed += OnWindowClosed;
            RefreshDynamicHeaderAndLanguageUI();
            AppLogger.Info("==================================================");
            AppLogger.Info($"ChaosBoost Tweaker v{AppPaths.AppVersion} started. Lang={LocalizationManager.CurrentLanguage} DataDir={AppPaths.DataDirectory}");
        }

        public void SelectTab(string tabKey)
        {
            switch (tabKey.ToLowerInvariant())
            {
                case "performance":
                    MenuAktifEt(Visibility.Hidden, Visibility.Visible, Visibility.Hidden, Visibility.Hidden);
                    break;
                case "armory":
                    MenuAktifEt(Visibility.Hidden, Visibility.Hidden, Visibility.Visible, Visibility.Hidden);
                    break;
                case "ltsc":
                    MenuAktifEt(Visibility.Hidden, Visibility.Hidden, Visibility.Hidden, Visibility.Visible);
                    break;
                default:
                    MenuAktifEt(Visibility.Visible, Visibility.Hidden, Visibility.Hidden, Visibility.Hidden);
                    break;
            }
        }

        private void OnWindowClosed(object? sender, EventArgs e)
        {
            LocalizationManager.LanguageChanged -= OnLanguageChanged;
        }

        private void OnLanguageChanged(object? sender, EventArgs e)
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.Invoke(RefreshDynamicHeaderAndLanguageUI);
                return;
            }

            RefreshDynamicHeaderAndLanguageUI();
        }

        private void RefreshDynamicHeaderAndLanguageUI()
        {
            TxtVersion.Text = $"{LocalizationManager.Get("Sidebar_Subtitle")} • v{AppPaths.AppVersion}";

            bool isTr = string.Equals(LocalizationManager.CurrentLanguage, "tr", StringComparison.OrdinalIgnoreCase);
            BtnLangEn.Background = isTr ? InactiveLangBg : ActiveLangBg;
            BtnLangEn.Foreground = isTr ? InactiveLangFg : ActiveLangFg;
            BtnLangTr.Background = isTr ? ActiveLangBg : InactiveLangBg;
            BtnLangTr.Foreground = isTr ? ActiveLangFg : InactiveLangFg;

            if (_showingReadyStatus)
            {
                TxtDurum.Text = LocalizationManager.Get("Status_Ready");
            }
        }

        private void BtnLangEn_Click(object sender, RoutedEventArgs e)
        {
            LocalizationManager.SetLanguage("en", persist: true);
        }

        private void BtnLangTr_Click(object sender, RoutedEventArgs e)
        {
            LocalizationManager.SetLanguage("tr", persist: true);
        }

        private void DurumGuncelle(string mesaj, bool aktifMi, bool hataMi = false)
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.Invoke(() => DurumGuncelle(mesaj, aktifMi, hataMi));
                return;
            }

            _showingReadyStatus = false;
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
                AppLogger.Error($"Unexpected error during {context}.", ex);
                DurumGuncelle(LocalizationManager.Format("Status_UnexpectedError", context, ex.Message), false, true);
            }
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                DragMove();
        }

        private void KapatButonu_Click(object sender, RoutedEventArgs e)
        {
            AppLogger.Info("ChaosBoost Tweaker closed.");
            Application.Current.Shutdown();
        }

        private void MenuAktifEt(Visibility h, Visibility p, Visibility c, Visibility l)
        {
            PanelHizliAyarlar.Visibility = h;
            PanelPerformans.Visibility = p;
            PanelCephanelik.Visibility = c;
            PanelLTSC.Visibility = l;
        }

        private void MenuHizliAyarlar_Click(object sender, RoutedEventArgs e) => SelectTab("quick");
        private void MenuPerformans_Click(object sender, RoutedEventArgs e) => SelectTab("performance");
        private void MenuCephanelik_Click(object sender, RoutedEventArgs e) => SelectTab("armory");
        private void MenuLTSC_Click(object sender, RoutedEventArgs e) => SelectTab("ltsc");

        private void BtnOpenDataFolder_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                AppPaths.EnsureDirectory(AppPaths.DataDirectory);
                using var process = Process.Start(new ProcessStartInfo("explorer.exe", $"\"{AppPaths.DataDirectory}\"")
                {
                    UseShellExecute = true
                });
                DurumGuncelle(LocalizationManager.Format("Status_DataFolderOpened", AppPaths.DataDirectory), false);
            }
            catch (Exception ex)
            {
                AppLogger.Error("Could not open data folder.", ex);
                DurumGuncelle(LocalizationManager.Format("Status_DataFolderFailed", ex.Message), false, true);
            }
        }

        // =========================================================
        // 1. QUICK TWEAKS (BACKED UP & REVERSIBLE)
        // =========================================================
        private void BtnRestorePoint_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            DurumGuncelle(LocalizationManager.Get("Status_RestorePoint_Working"), true);
            CommandResult result = await SystemCommandRunner.RunPowerShellAsync(
                "Checkpoint-Computer -Description 'ChaosBoost Tweaker' -RestorePointType 'MODIFY_SETTINGS'");
            DurumGuncelle(
                LocalizationManager.Get(result.Success ? "Status_RestorePoint_Ok" : "Status_RestorePoint_Fail"),
                false,
                !result.Success);
        }, "Restore Point");

        private void BtnTelemetriKapat_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            const string tweakId = "quick.telemetry";
            DurumGuncelle(LocalizationManager.Get("Status_Telemetry_Working"), true);
            TweakBackupStore.CaptureIfNotBackedUp(tweakId, s =>
            {
                TweakBackupStore.CaptureRegistryValue(s, "HKLM", @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry");
                TweakBackupStore.CaptureService(s, "DiagTrack");
            });

            bool reg = RegistryHelper.SetValue("HKLM", @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry", 0, RegistryValueKind.DWord);
            bool svc = await SystemCommandRunner.ConfigureServiceAsync("DiagTrack", startType: 4, stopService: true);
            DurumGuncelle(
                LocalizationManager.Get(reg && svc ? "Status_Telemetry_Ok" : "Status_Telemetry_Fail"),
                false,
                !reg || !svc);
        }, "Telemetry");

        private void BtnTelemetriGeriAl_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            const string tweakId = "quick.telemetry";
            DurumGuncelle(LocalizationManager.Get("Status_Telemetry_Undo_Working"), true);
            if (TweakBackupStore.TryGetBackup(tweakId, out TweakSnapshot? snapshot) && snapshot != null)
            {
                bool reg = TweakBackupStore.RestoreRegistryAndKeys(snapshot);
                bool svc = await TweakBackupStore.RestoreServicesAsync(snapshot);
                if (reg && svc) TweakBackupStore.RemoveBackup(tweakId);
                DurumGuncelle(
                    LocalizationManager.Get(reg && svc ? "Status_Telemetry_Undo_Ok" : "Status_Telemetry_Undo_Partial"),
                    false,
                    !reg || !svc);
                return;
            }

            bool fallbackReg = RegistryHelper.DeleteValue("HKLM", @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry");
            bool fallbackSvc = await SystemCommandRunner.ConfigureServiceAsync("DiagTrack", startType: 2, startService: true);
            DurumGuncelle(
                LocalizationManager.Get(fallbackReg && fallbackSvc ? "Status_Telemetry_Undo_FallbackOk" : "Status_Telemetry_Undo_FallbackFail"),
                false,
                !fallbackReg || !fallbackSvc);
        }, "Telemetry Undo");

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
            DurumGuncelle(LocalizationManager.Get(a && b ? "Status_Bing_Ok" : "Status_Bing_Fail"), false, !a || !b);
        }

        private void BtnBingGeriAl_Click(object sender, RoutedEventArgs e) =>
            RestoreRegistryOnly("quick.bing_search", LocalizationManager.Get("Name_Bing"), () =>
                RegistryHelper.DeleteValue("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Search", "BingSearchEnabled") &&
                RegistryHelper.DeleteValue("HKCU", @"Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions"));

        private void BtnCortanaKapat_Click(object sender, RoutedEventArgs e) =>
            ApplySingleDword("quick.cortana", "HKLM", @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "AllowCortana", 0,
                "Status_Cortana_Ok", "Status_Cortana_Fail");

        private void BtnCortanaGeriAl_Click(object sender, RoutedEventArgs e) =>
            RestoreRegistryOnly("quick.cortana", LocalizationManager.Get("Name_Cortana"), () =>
                RegistryHelper.DeleteValue("HKLM", @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "AllowCortana"));

        private void BtnAdIdKapat_Click(object sender, RoutedEventArgs e) =>
            ApplySingleDword("quick.ad_id", "HKCU", @"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo", "Enabled", 0,
                "Status_AdId_Ok", "Status_AdId_Fail");

        private void BtnAdIdGeriAl_Click(object sender, RoutedEventArgs e) =>
            RestoreRegistryOnly("quick.ad_id", LocalizationManager.Get("Name_AdId"), () =>
                RegistryHelper.DeleteValue("HKCU", @"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo", "Enabled"));

        private void BtnWERKapat_Click(object sender, RoutedEventArgs e) =>
            ApplySingleDword("quick.wer", "HKLM", @"SOFTWARE\Policies\Microsoft\Windows\Windows Error Reporting", "Disabled", 1,
                "Status_WER_Ok", "Status_WER_Fail");

        private void BtnWERGeriAl_Click(object sender, RoutedEventArgs e) =>
            RestoreRegistryOnly("quick.wer", LocalizationManager.Get("Name_WER"), () =>
                RegistryHelper.DeleteValue("HKLM", @"SOFTWARE\Policies\Microsoft\Windows\Windows Error Reporting", "Disabled"));

        private void BtnKonumKapat_Click(object sender, RoutedEventArgs e) =>
            ApplySingleDword("quick.location", "HKLM", @"SOFTWARE\Policies\Microsoft\Windows\LocationAndSensors", "DisableLocation", 1,
                "Status_Location_Ok", "Status_Location_Fail");

        private void BtnKonumGeriAl_Click(object sender, RoutedEventArgs e) =>
            RestoreRegistryOnly("quick.location", LocalizationManager.Get("Name_Location"), () =>
                RegistryHelper.DeleteValue("HKLM", @"SOFTWARE\Policies\Microsoft\Windows\LocationAndSensors", "DisableLocation"));

        private void BtnUpdateKapat_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            if (MessageBox.Show(
                    LocalizationManager.Get("Dialog_Update_Body"),
                    LocalizationManager.Get("Dialog_Update_Title"),
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;

            const string tweakId = "quick.windows_update";
            DurumGuncelle(LocalizationManager.Get("Status_Update_Working"), true);
            TweakBackupStore.CaptureIfNotBackedUp(tweakId, s =>
            {
                TweakBackupStore.CaptureRegistryValue(s, "HKLM", @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU", "NoAutoUpdate");
                TweakBackupStore.CaptureService(s, "wuauserv");
            });

            bool reg = RegistryHelper.SetValue("HKLM", @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU", "NoAutoUpdate", 1, RegistryValueKind.DWord);
            bool svc = await SystemCommandRunner.ConfigureServiceAsync("wuauserv", startType: 4, stopService: true);
            DurumGuncelle(
                LocalizationManager.Get(reg && svc ? "Status_Update_Ok" : "Status_Update_Fail"),
                false,
                !reg || !svc);
        }, "Windows Update");

        private void BtnUpdateGeriAl_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            const string tweakId = "quick.windows_update";
            DurumGuncelle(LocalizationManager.Get("Status_Update_Undo_Working"), true);
            if (TweakBackupStore.TryGetBackup(tweakId, out TweakSnapshot? snapshot) && snapshot != null)
            {
                bool reg = TweakBackupStore.RestoreRegistryAndKeys(snapshot);
                bool svc = await TweakBackupStore.RestoreServicesAsync(snapshot);
                if (reg && svc) TweakBackupStore.RemoveBackup(tweakId);
                DurumGuncelle(
                    LocalizationManager.Get(reg && svc ? "Status_Update_Undo_Ok" : "Status_Update_Undo_Partial"),
                    false,
                    !reg || !svc);
                return;
            }

            bool fallbackReg = RegistryHelper.DeleteValue("HKLM", @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU", "NoAutoUpdate");
            bool fallbackSvc = await SystemCommandRunner.ConfigureServiceAsync("wuauserv", startType: 3, startService: true);
            DurumGuncelle(
                LocalizationManager.Get(fallbackReg && fallbackSvc ? "Status_Update_Undo_FallbackOk" : "Status_Update_Undo_FallbackFail"),
                false,
                !fallbackReg || !fallbackSvc);
        }, "Windows Update Undo");

        private void BtnClassicNotepad_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(
                LocalizationManager.Get("Dialog_Notepad_Body"),
                LocalizationManager.Get("Dialog_Notepad_Title"),
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            DurumGuncelle(LocalizationManager.Get("Status_Notepad_Info"), false);
        }

        private void BtnClassicNotepadGeriAl_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                using var process = Process.Start(new ProcessStartInfo("ms-windows-store://pdp/?productid=9MSMLRH6LZF3")
                {
                    UseShellExecute = true
                });
                DurumGuncelle(LocalizationManager.Get("Status_Notepad_StoreOk"), false);
            }
            catch (Exception ex)
            {
                AppLogger.Error("Could not open Microsoft Store.", ex);
                DurumGuncelle(LocalizationManager.Get("Status_Notepad_StoreFail"), false, true);
            }
        }

        private void BtnEdgeSil_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            if (MessageBox.Show(
                    LocalizationManager.Get("Dialog_Edge_Body"),
                    LocalizationManager.Get("Dialog_Edge_Title"),
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;

            DurumGuncelle(LocalizationManager.Get("Status_Edge_Searching"), true);
            string? setupExe = FindLatestEdgeSetupExe();
            if (setupExe == null)
            {
                DurumGuncelle(LocalizationManager.Get("Status_Edge_NotFound"), false, true);
                return;
            }

            DurumGuncelle(LocalizationManager.Get("Status_Edge_Working"), true);
            CommandResult result = await SystemCommandRunner.RunProcessAsync(
                setupExe,
                "--uninstall --system-level --verbose-logging --force-uninstall");
            DurumGuncelle(
                result.Success
                    ? LocalizationManager.Get("Status_Edge_Ok")
                    : LocalizationManager.Format("Status_Edge_Fail", result.ExitCode),
                false,
                !result.Success);
        }, "Edge Uninstall");

        private void BtnExplorerYenile_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            DurumGuncelle(LocalizationManager.Get("Status_Explorer_Working"), true);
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
                        AppLogger.Warn($"explorer.exe stop warning: {ex.Message}");
                    }
                }
            }

            await Task.Delay(400);
            if (Process.GetProcessesByName("explorer").Length == 0)
            {
                using var started = Process.Start(new ProcessStartInfo("explorer.exe") { UseShellExecute = true });
            }

            DurumGuncelle(LocalizationManager.Get("Status_Explorer_Ok"), false);
        }, "Explorer Restart");

        // =========================================================
        // 2. PERFORMANCE & NETWORK (BACKED UP & REVERSIBLE)
        // =========================================================
        private void BtnUltimatePower_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            const string tweakId = "perf.ultimate_power";
            DurumGuncelle(LocalizationManager.Get("Status_Power_Working"), true);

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
                LocalizationManager.Get(activated ? "Status_Power_Ok" : "Status_Power_Fail"),
                false,
                !activated);
        }, "Ultimate Power Plan");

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
                    ? LocalizationManager.Get(hadBackup ? "Status_Power_Undo_Ok" : "Status_Power_Undo_FallbackOk")
                    : LocalizationManager.Get("Status_Power_Undo_Fail"),
                false,
                !result.Success);
        }, "Power Plan Undo");

        private void BtnVBS_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            if (MessageBox.Show(
                    LocalizationManager.Get("Dialog_VBS_Body"),
                    LocalizationManager.Get("Dialog_VBS_Title"),
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;

            const string tweakId = "perf.vbs_hypervisor";
            DurumGuncelle(LocalizationManager.Get("Status_VBS_Working"), true);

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
                LocalizationManager.Get(bcdSet.Success && reg ? "Status_VBS_Ok" : "Status_VBS_Fail"),
                false,
                !bcdSet.Success || !reg);
        }, "VBS Disable");

        private void BtnVBSGeriAl_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            const string tweakId = "perf.vbs_hypervisor";
            DurumGuncelle(LocalizationManager.Get("Status_VBS_Undo_Working"), true);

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
                    LocalizationManager.Get(reg && bcdOk ? "Status_VBS_Undo_Ok" : "Status_VBS_Undo_Partial"),
                    false,
                    !reg || !bcdOk);
                return;
            }

            bool fallbackReg = RegistryHelper.DeleteValue("HKLM", @"SYSTEM\CurrentControlSet\Control\DeviceGuard", "EnableVirtualizationBasedSecurity");
            bool fallbackBcd = (await SystemCommandRunner.RunProcessAsync("bcdedit.exe", "/set {current} hypervisorlaunchtype auto")).Success;
            DurumGuncelle(
                LocalizationManager.Get(fallbackReg && fallbackBcd ? "Status_VBS_Undo_FallbackOk" : "Status_VBS_Undo_FallbackFail"),
                false,
                !fallbackReg || !fallbackBcd);
        }, "VBS Undo");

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
            DurumGuncelle(LocalizationManager.Get(a && b ? "Status_XboxDVR_Ok" : "Status_XboxDVR_Fail"), false, !a || !b);
        }

        private void BtnXboxDVRGeriAl_Click(object sender, RoutedEventArgs e) =>
            RestoreRegistryOnly("perf.xbox_dvr", LocalizationManager.Get("Name_XboxDVR"), () =>
                RegistryHelper.DeleteValue("HKCU", @"System\GameConfigStore", "GameDVR_Enabled") &&
                RegistryHelper.DeleteValue("HKLM", @"SOFTWARE\Policies\Microsoft\Windows\GameDVR", "AllowGameDVR"));

        private void BtnHibernate_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            const string tweakId = "perf.hibernate";
            DurumGuncelle(LocalizationManager.Get("Status_Hibernate_Working"), true);
            TweakBackupStore.CaptureIfNotBackedUp(tweakId, s =>
                TweakBackupStore.CaptureRegistryValue(s, "HKLM", @"SYSTEM\CurrentControlSet\Control\Power", "HibernateEnabled"));

            CommandResult result = await SystemCommandRunner.RunProcessAsync("powercfg.exe", "-h off");
            DurumGuncelle(
                LocalizationManager.Get(result.Success ? "Status_Hibernate_Ok" : "Status_Hibernate_Fail"),
                false,
                !result.Success);
        }, "Hibernate Disable");

        private void BtnHibernateGeriAl_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            const string tweakId = "perf.hibernate";
            DurumGuncelle(LocalizationManager.Get("Status_Hibernate_Undo_Working"), true);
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
                    ? LocalizationManager.Get(shouldEnable ? "Status_Hibernate_Undo_Enabled" : "Status_Hibernate_Undo_KeptOff")
                    : LocalizationManager.Get("Status_Hibernate_Undo_Fail"),
                false,
                !powerResult.Success || !regOk);
        }, "Hibernate Undo");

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
            DurumGuncelle(LocalizationManager.Get(a && b && c ? "Status_MouseAccel_Ok" : "Status_MouseAccel_Fail"), false, !(a && b && c));
        }

        private void BtnMouseAccelGeriAl_Click(object sender, RoutedEventArgs e) =>
            RestoreRegistryOnly("perf.mouse_accel", LocalizationManager.Get("Name_MouseAccel"), () =>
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
            DurumGuncelle(LocalizationManager.Get(a && b && c ? "Status_StickyKeys_Ok" : "Status_StickyKeys_Fail"), false, !(a && b && c));
        }

        private void BtnStickyKeysGeriAl_Click(object sender, RoutedEventArgs e) =>
            RestoreRegistryOnly("perf.sticky_keys", LocalizationManager.Get("Name_StickyKeys"), () =>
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
            DurumGuncelle(LocalizationManager.Get(a && b ? "Status_FSO_Ok" : "Status_FSO_Fail"), false, !a || !b);
        }

        private void BtnFSOGeriAl_Click(object sender, RoutedEventArgs e) =>
            RestoreRegistryOnly("perf.fso", LocalizationManager.Get("Name_FSO"), () =>
                RegistryHelper.DeleteValue("HKCU", @"System\GameConfigStore", "GameDVR_FSEBehaviorMode") &&
                RegistryHelper.DeleteValue("HKCU", @"System\GameConfigStore", "GameDVR_HonorUserFSEBehaviorMode"));

        private void BtnSysMain_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            const string tweakId = "perf.sysmain";
            DurumGuncelle(LocalizationManager.Get("Status_SysMain_Working"), true);
            TweakBackupStore.CaptureIfNotBackedUp(tweakId, s =>
                TweakBackupStore.CaptureService(s, "SysMain"));

            bool ok = await SystemCommandRunner.ConfigureServiceAsync("SysMain", startType: 4, stopService: true);
            DurumGuncelle(LocalizationManager.Get(ok ? "Status_SysMain_Ok" : "Status_SysMain_Fail"), false, !ok);
        }, "SysMain");

        private void BtnSysMainGeriAl_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            const string tweakId = "perf.sysmain";
            DurumGuncelle(LocalizationManager.Get("Status_SysMain_Undo_Working"), true);
            if (TweakBackupStore.TryGetBackup(tweakId, out TweakSnapshot? snapshot) && snapshot != null)
            {
                bool ok = await TweakBackupStore.RestoreServicesAsync(snapshot);
                if (ok) TweakBackupStore.RemoveBackup(tweakId);
                DurumGuncelle(LocalizationManager.Get(ok ? "Status_SysMain_Undo_Ok" : "Status_SysMain_Undo_Fail"), false, !ok);
                return;
            }

            bool fallback = await SystemCommandRunner.ConfigureServiceAsync("SysMain", startType: 2, startService: true);
            DurumGuncelle(
                LocalizationManager.Get(fallback ? "Status_SysMain_Undo_FallbackOk" : "Status_SysMain_Undo_Fail"),
                false,
                !fallback);
        }, "SysMain Undo");

        private void BtnNetThrottling_Click(object sender, RoutedEventArgs e) =>
            ApplySingleDword(
                "perf.net_throttling",
                "HKLM",
                @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile",
                "NetworkThrottlingIndex",
                unchecked((int)0xFFFFFFFF),
                "Status_NetThrottling_Ok",
                "Status_NetThrottling_Fail");

        private void BtnNetThrottlingGeriAl_Click(object sender, RoutedEventArgs e) =>
            RestoreRegistryOnly("perf.net_throttling", LocalizationManager.Get("Name_NetThrottling"), () =>
                RegistryHelper.SetValue(
                    "HKLM",
                    @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile",
                    "NetworkThrottlingIndex",
                    10,
                    RegistryValueKind.DWord));

        private void BtnDNS_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            const string tweakId = "perf.dns_cloudflare";
            DurumGuncelle(LocalizationManager.Get("Status_DNS_Working"), true);

            CommandResult listResult = await SystemCommandRunner.RunPowerShellAsync(
                "Get-NetAdapter | Where-Object { $_.Status -eq 'Up' } | Select-Object -ExpandProperty InterfaceGuid");

            if (!listResult.Success || string.IsNullOrWhiteSpace(listResult.StdOut))
            {
                DurumGuncelle(LocalizationManager.Get("Status_DNS_NoAdapter"), false, true);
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
                LocalizationManager.Get(setResult.Success ? "Status_DNS_Ok" : "Status_DNS_Fail"),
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
                        LocalizationManager.Get("Dialog_DNS_Undo_Body"),
                        LocalizationManager.Get("Dialog_DNS_Undo_Title"),
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Question) != MessageBoxResult.Yes)
                    return;

                DurumGuncelle(LocalizationManager.Get("Status_DNS_ResetWorking"), true);
                CommandResult reset = await SystemCommandRunner.RunPowerShellAsync(
                    "Get-NetAdapter | Where-Object { $_.Status -eq 'Up' } | Set-DnsClientServerAddress -ResetServerAddresses");
                DurumGuncelle(
                    LocalizationManager.Get(reset.Success ? "Status_DNS_ResetOk" : "Status_DNS_ResetFail"),
                    false,
                    !reset.Success);
                return;
            }

            var adapterStates = JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? new();
            DurumGuncelle(LocalizationManager.Get("Status_DNS_Undo_Working"), true);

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
                LocalizationManager.Get(allOk ? "Status_DNS_Undo_Ok" : "Status_DNS_Undo_Partial"),
                false,
                !allOk);
        }, "DNS Undo");

        private void BtnSMBv1_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            DurumGuncelle(LocalizationManager.Get("Status_SMBv1_Working"), true);
            CommandResult result = await SystemCommandRunner.RunDismAsync(
                "/online /Disable-Feature /FeatureName:SMB1Protocol /Quiet /NoRestart");
            DurumGuncelle(
                result.Success
                    ? LocalizationManager.Get(result.RebootRequired ? "Status_SMBv1_OkReboot" : "Status_SMBv1_Ok")
                    : LocalizationManager.Format("Status_SMBv1_Fail", result.ExitCode),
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
                LocalizationManager.Get(ok ? "Status_Win11Menu_Ok" : "Status_Win11Menu_Fail"),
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
                LocalizationManager.Get(ok ? "Status_Win11Menu_Undo_Ok" : "Status_Win11Menu_Undo_Fail"),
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
                LocalizationManager.Get(a && b ? "Status_ShowHidden_Ok" : "Status_ShowHidden_Fail"),
                false,
                !a || !b);
        }

        private void BtnShowHiddenGeriAl_Click(object sender, RoutedEventArgs e) =>
            RestoreRegistryOnly("perf.show_hidden", LocalizationManager.Get("Name_ShowHidden"), () =>
                RegistryHelper.SetValue("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Hidden", 2, RegistryValueKind.DWord) &&
                RegistryHelper.SetValue("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "HideFileExt", 1, RegistryValueKind.DWord));

        private void BtnUwpBloat_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            if (MessageBox.Show(
                    LocalizationManager.Get("Dialog_UWP_Body"),
                    LocalizationManager.Get("Dialog_UWP_Title"),
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;

            DurumGuncelle(LocalizationManager.Get("Status_UWP_Working"), true);
            const string script =
                "$patterns = @('*bing*', '*people*', '*solitaire*', '*zune*'); " +
                "foreach ($p in $patterns) { Get-AppxPackage $p | Remove-AppxPackage -ErrorAction SilentlyContinue }";
            CommandResult result = await SystemCommandRunner.RunPowerShellAsync(script);
            DurumGuncelle(
                LocalizationManager.Get(result.Success ? "Status_UWP_Ok" : "Status_UWP_Fail"),
                false,
                !result.Success);
        }, "UWP Removal");

        // =========================================================
        // 3. ARMORY (WINGET + VERIFIED EXTERNAL TOOLS)
        // =========================================================
        private async Task WingetKurAsync(string packageId)
        {
            if (_packageOpInProgress)
            {
                DurumGuncelle(LocalizationManager.Get("Status_PkgBusy"), true);
                return;
            }

            _packageOpInProgress = true;
            try
            {
                DurumGuncelle(LocalizationManager.Format("Status_Winget_Working", packageId), true);
                WingetResult result = await SystemCommandRunner.RunWingetInstallAsync(packageId);
                switch (result.Status)
                {
                    case WingetInstallStatus.Installed:
                        DurumGuncelle(LocalizationManager.Format("Status_Winget_Installed", packageId), false);
                        break;
                    case WingetInstallStatus.AlreadyUpToDate:
                        DurumGuncelle(LocalizationManager.Format("Status_Winget_UpToDate", packageId), false);
                        break;
                    case WingetInstallStatus.NotAvailable:
                        DurumGuncelle(LocalizationManager.Get("Status_Winget_NotAvailable"), false, true);
                        break;
                    default:
                        DurumGuncelle(LocalizationManager.Format("Status_Winget_Failed", packageId, result.ExitCode), false, true);
                        break;
                }
            }
            finally
            {
                _packageOpInProgress = false;
            }
        }

        private async Task WingetBatchKurAsync(string batchNameKey, string[] packageIds)
        {
            if (_packageOpInProgress)
            {
                DurumGuncelle(LocalizationManager.Get("Status_PkgBusy"), true);
                return;
            }

            string batchName = LocalizationManager.Get(batchNameKey);
            _packageOpInProgress = true;
            int okCount = 0;
            int alreadyCount = 0;
            int failCount = 0;
            try
            {
                for (int i = 0; i < packageIds.Length; i++)
                {
                    string id = packageIds[i];
                    DurumGuncelle(LocalizationManager.Format("Status_Winget_BatchItem", batchName, i + 1, packageIds.Length, id), true);
                    WingetResult result = await SystemCommandRunner.RunWingetInstallAsync(id);

                    if (result.Status == WingetInstallStatus.NotAvailable)
                    {
                        DurumGuncelle(LocalizationManager.Get("Status_Winget_NotAvailable"), false, true);
                        return;
                    }

                    if (result.Status == WingetInstallStatus.Installed) okCount++;
                    else if (result.Status == WingetInstallStatus.AlreadyUpToDate) alreadyCount++;
                    else failCount++;
                }

                DurumGuncelle(
                    LocalizationManager.Format("Status_Winget_BatchDone", batchName, okCount, alreadyCount, failCount),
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
                    LocalizationManager.Get("Dialog_EssentialPack_Body"),
                    LocalizationManager.Get("Dialog_EssentialPack_Title"),
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            await WingetBatchKurAsync("Batch_Essential", new[]
            {
                "7zip.7zip",
                "Notepad++.Notepad++",
                "voidtools.Everything",
                "VideoLAN.VLC"
            });
        }, "Essential Pack");

        private void BtnVCRedistKur_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(() =>
            WingetBatchKurAsync("Batch_VCRedist", new[]
            {
                "Microsoft.VCRedist.2015+.x64",
                "Microsoft.VCRedist.2015+.x86"
            }), "VC++ Redistributable");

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
                DurumGuncelle(LocalizationManager.Get("Status_PkgBusy"), true);
                return;
            }

            ExternalToolSpec spec = ExternalToolsManifest.SplitWireTurkey;
            string prompt = LocalizationManager.Format(
                "Dialog_SplitWire_Body",
                spec.DisplayName,
                spec.Version,
                spec.ApproximateSizeLabel,
                spec.Author);
            if (MessageBox.Show(prompt, LocalizationManager.Get("Dialog_SplitWire_Title"), MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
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
                    DurumGuncelle(LocalizationManager.Get("Status_SplitWire_Reboot"), false);
                    return;
                }

                string? exePath = ExternalInstallerService.FindSplitWireExecutable();
                if (exePath == null)
                {
                    DurumGuncelle(LocalizationManager.Get("Status_SplitWire_PathNotFound"), false);
                    return;
                }

                LaunchResult launch = ExternalInstallerService.LaunchApplication(exePath);
                if (launch.Launched)
                    DurumGuncelle(LocalizationManager.Get("Status_SplitWire_Opened"), false);
                else if (launch.CancelledByUser)
                    DurumGuncelle(LocalizationManager.Get("Status_SplitWire_LaunchCancelled"), false);
                else
                    DurumGuncelle(LocalizationManager.Format("Status_SplitWire_LaunchFail", launch.Error ?? string.Empty), false, true);
            }
            catch (Exception ex)
            {
                AppLogger.Error("SplitWire-Turkey download/install error.", ex);
                DurumGuncelle(LocalizationManager.Format("Status_SplitWire_Error", ex.Message), false, true);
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
                DurumGuncelle(LocalizationManager.Get("Status_PkgBusy"), true);
                return;
            }

            ExternalToolSpec spec = ExternalToolsManifest.SoundVibe;
            string prompt = LocalizationManager.Format(
                "Dialog_SoundVibe_Body",
                spec.DisplayName,
                spec.Version,
                spec.ApproximateSizeLabel,
                spec.Author);
            if (MessageBox.Show(prompt, LocalizationManager.Get("Dialog_SoundVibe_Title"), MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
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
                AppLogger.Error("SoundVibe download/install error.", ex);
                DurumGuncelle(LocalizationManager.Format("Status_SoundVibe_Error", ex.Message), false, true);
            }
            finally
            {
                _packageOpInProgress = false;
            }
        }, "SoundVibe");

        // =========================================================
        // 4. LTSC MODULES
        // =========================================================
        private void BtnXboxKur_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(() =>
            WingetBatchKurAsync("Batch_Xbox", new[] { "9MV0B5HZVK9Z", "9NZKPSTSNW4P" }), "Xbox Services");

        private void BtnMsStore_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            DurumGuncelle(LocalizationManager.Get("Status_Store_Working"), true);
            CommandResult result = await SystemCommandRunner.RunProcessAsync("wsreset.exe", "-i");
            DurumGuncelle(
                result.Success
                    ? LocalizationManager.Get("Status_Store_Ok")
                    : LocalizationManager.Format("Status_Store_Fail", result.ExitCode),
                false,
                !result.Success);
        }, "Microsoft Store");

        private void BtnModernAppsKur_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(() =>
            WingetBatchKurAsync("Batch_ModernApps", new[] { "9WZDNCRFHVN5", "9MZ95KL8MR0L" }), "Modern Windows Tools");

        private void BtnCodecKur_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(() =>
            WingetBatchKurAsync("Batch_Codecs", new[] { "9N4WGH0Z6VHQ", "9N4D0MSV0403" }), "Media Extensions");

        private void BtnClassicPhoto_Click(object sender, RoutedEventArgs e)
        {
            const string tweakId = "ltsc.classic_photo_viewer";
            const string keyPath = @"jpegfile\shell\open\command";
            const string commandValue = @"%SystemRoot%\System32\rundll32.exe ""%ProgramFiles%\Windows Photo Viewer\PhotoViewer.dll"", ImageView_Fullscreen %1";

            TweakBackupStore.CaptureIfNotBackedUp(tweakId, s =>
                TweakBackupStore.CaptureRegistryValue(s, "HKCR", keyPath, string.Empty));

            bool ok = RegistryHelper.SetValue("HKCR", keyPath, string.Empty, commandValue, RegistryValueKind.ExpandString);
            DurumGuncelle(
                LocalizationManager.Get(ok ? "Status_ClassicPhoto_Ok" : "Status_ClassicPhoto_Fail"),
                false,
                !ok);
        }

        private void BtnClassicPhotoGeriAl_Click(object sender, RoutedEventArgs e) =>
            RestoreRegistryOnly("ltsc.classic_photo_viewer", LocalizationManager.Get("Name_ClassicPhoto"), () =>
                RegistryHelper.DeleteValue("HKCR", @"jpegfile\shell\open\command", string.Empty));

        private void BtnDirectPlay_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            DurumGuncelle(LocalizationManager.Get("Status_DirectPlay_Working"), true);
            CommandResult result = await SystemCommandRunner.RunDismAsync(
                "/online /Enable-Feature /FeatureName:DirectPlay /All /Quiet /NoRestart");
            DurumGuncelle(
                result.Success
                    ? LocalizationManager.Get(result.RebootRequired ? "Status_DirectPlay_OkReboot" : "Status_DirectPlay_Ok")
                    : LocalizationManager.Format("Status_DirectPlay_Fail", result.ExitCode),
                false,
                !result.Success);
        }, "DirectPlay");

        private void BtnNet35_Click(object sender, RoutedEventArgs e) => RunGuardedAsync(async () =>
        {
            DurumGuncelle(LocalizationManager.Get("Status_Net35_Working"), true);
            CommandResult result = await SystemCommandRunner.RunDismAsync(
                "/online /Enable-Feature /FeatureName:NetFx3 /All /Quiet /NoRestart");
            DurumGuncelle(
                result.Success
                    ? LocalizationManager.Get(result.RebootRequired ? "Status_Net35_OkReboot" : "Status_Net35_Ok")
                    : LocalizationManager.Format("Status_Net35_Fail", result.ExitCode),
                false,
                !result.Success);
        }, ".NET Framework 3.5");

        // =========================================================
        // 5. HELPERS
        // =========================================================
        private void ApplySingleDword(
            string tweakId,
            string hive,
            string subKeyPath,
            string valueName,
            int targetValue,
            string successKey,
            string errorKey)
        {
            TweakBackupStore.CaptureIfNotBackedUp(tweakId, s =>
                TweakBackupStore.CaptureRegistryValue(s, hive, subKeyPath, valueName));

            bool ok = RegistryHelper.SetValue(hive, subKeyPath, valueName, targetValue, RegistryValueKind.DWord);
            DurumGuncelle(LocalizationManager.Get(ok ? successKey : errorKey), false, !ok);
        }

        private void RestoreRegistryOnly(string tweakId, string displayName, Func<bool> fallbackAction)
        {
            if (TweakBackupStore.TryGetBackup(tweakId, out TweakSnapshot? snapshot) && snapshot != null)
            {
                bool ok = TweakBackupStore.RestoreRegistryAndKeys(snapshot);
                if (ok) TweakBackupStore.RemoveBackup(tweakId);
                DurumGuncelle(
                    LocalizationManager.Format(ok ? "Status_RestoreReg_Ok" : "Status_RestoreReg_Fail", displayName),
                    false,
                    !ok);
                return;
            }

            bool fallbackOk = fallbackAction();
            DurumGuncelle(
                LocalizationManager.Format(fallbackOk ? "Status_RestoreReg_FallbackOk" : "Status_RestoreReg_FallbackFail", displayName),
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
