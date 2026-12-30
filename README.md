🌐 **English** | [Türkçe](README.tr.md)

# ChaosBoost Tweaker

[![.NET](https://img.shields.io/badge/.NET-8.0%20(net8.0--windows)-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Platform](https://img.shields.io/badge/Windows-10%20%2F%2011%20(x64)-0078D4?logo=windows&logoColor=white)](https://www.microsoft.com/windows)
[![License](https://img.shields.io/github/license/QT-DelayLess/ChaosBoost-Tweaker)](https://github.com/QT-DelayLess/ChaosBoost-Tweaker)
[![Latest Release](https://img.shields.io/github/v/release/QT-DelayLess/ChaosBoost-Tweaker?include_prereleases&sort=semver)](https://github.com/QT-DelayLess/ChaosBoost-Tweaker/releases)
[![Build & Release](https://github.com/QT-DelayLess/ChaosBoost-Tweaker/actions/workflows/build-release.yml/badge.svg)](https://github.com/QT-DelayLess/ChaosBoost-Tweaker/actions/workflows/build-release.yml)

A C# / WPF desktop utility for managing common Windows 10/11 system settings, installing everyday apps via WinGet, and fetching pinned optional tools with fail-closed SHA-256 verification.

> **Language Support:** Built-in dynamic **`EN | TR`** switcher in the left sidebar. On first launch it automatically matches your Windows UI language (`tr` → Turkish, otherwise English) and saves your choice to `settings.json`.

---

## Overview

ChaosBoost Tweaker consolidates registry policies, service toggles, power plans, DISM optional features, and WinGet package installs into a single Windows desktop interface with explicit state backups and structured local logging.

**What it does *not* claim:**
- It does **not** guarantee higher FPS, lower ping, or universal latency reductions across all hardware and Windows builds.
- It does **not** silently modify system settings, install third-party software, or enable DPI tools without explicit user confirmation.
- It does **not** promise one-click undo for destructive operations (such as Edge removal, UWP app removal, or DISM feature changes); those are separated and documented below.

<p align="center">
  <img src="docs/screenshots/quick-tweaks-en.png" alt="ChaosBoost Tweaker — Quick Tweaks (English UI)" width="880" />
</p>

---

## Screenshots

| Performance & Network | Armory (WinGet & External Tools) | LTSC Modules |
| :---: | :---: | :---: |
| ![Performance & Network](docs/screenshots/performance-en.png) | ![Armory](docs/screenshots/armory-en.png) | ![LTSC Modules](docs/screenshots/ltsc-en.png) |

---

## Features

| Tab | Capabilities |
| --- | --- |
| **Quick Tweaks** (`Hızlı Ayarlar`) | System Restore Point creation; telemetry (`AllowTelemetry` + `DiagTrack`), Start menu Bing search, Cortana, Advertising ID, Windows Error Reporting (WER), Location policy, and Windows Update (`NoAutoUpdate` + `wuauserv`) toggles; informational guidance for Classic Notepad; optional Edge uninstall attempt; Explorer restart. |
| **Performance & Network** (`Performans & Ağ`) | Ultimate Performance power plan, VBS / `hypervisorlaunchtype`, Xbox Game DVR, Hibernation (`powercfg -h`), Mouse Acceleration, Sticky Keys / Accessibility shortcuts, Fullscreen Optimizations (FSO), `SysMain`, `NetworkThrottlingIndex`, Cloudflare DNS (`1.1.1.1` / `1.0.0.1`), SMBv1 disablement (DISM), Windows 11 classic context menu, hidden files & extensions, and selected UWP app removal. |
| **Armory** (`Cephanelik`) | Silent **WinGet** installation for runtimes (VC++ 2015+ x64/x86, DirectX), archivers (7-Zip, WinRAR), utilities (Notepad++, Everything, SumatraPDF, ShareX, ImageGlass), media (VLC, Spotify), communication/internet (Discord, Telegram, qBittorrent), developer tools (Git, VS Code, PowerToys), and a one-click **Essential Pack** (7-Zip, Notepad++, Everything, VLC). Includes a separate, clearly labeled **Optional External Tools** section with SHA-256 verification. |
| **LTSC Modules** (`LTSC Modülleri`) | Optional Xbox Game Services, Microsoft Store (`wsreset -i`), Calculator & Snipping Tool, HEVC/VP9 media extensions, Classic Windows Photo Viewer association, DirectPlay (DISM), and .NET Framework 3.5 (DISM). |

---

## Rollback & Safety Matrix

Reversible tweaks automatically capture their **pre-change state** into `%LocalAppData%\ChaosBoostTweaker\TweakBackups.json` (falling back to `%TEMP%\ChaosBoostTweaker\` if `%LocalAppData%` is not writable) before the first change is applied. Pressing **Undo (`GERİ AL`)** restores the exact saved registry values, value kinds, missing-value states, service start types, power scheme GUID, `hypervisorlaunchtype`, or per-adapter DNS configuration.

| Tweak / Action | Category | Rollback Classification | Notes |
| --- | --- | --- | --- |
| Telemetry & `DiagTrack` | Quick Tweaks | **Reversible in-app (Undo + JSON Backup)** | Saves `AllowTelemetry` and `DiagTrack` start type. |
| Start Menu Bing Search | Quick Tweaks | **Reversible in-app (Undo + JSON Backup)** | Saves `BingSearchEnabled` & `DisableSearchBoxSuggestions`. |
| Cortana Policy | Quick Tweaks | **Reversible in-app (Undo + JSON Backup)** | Saves `AllowCortana`. |
| Advertising ID | Quick Tweaks | **Reversible in-app (Undo + JSON Backup)** | Saves `AdvertisingInfo\Enabled`. |
| Windows Error Reporting (WER) | Quick Tweaks | **Reversible in-app (Undo + JSON Backup)** | Saves `WER\Disabled`. |
| Location Policy | Quick Tweaks | **Reversible in-app (Undo + JSON Backup)** | Saves `DisableLocation`. |
| Windows Update (`wuauserv`) | Quick Tweaks | **Reversible in-app (Undo + JSON Backup)** | Saves `NoAutoUpdate` and `wuauserv` start type; confirmation required. |
| Ultimate Performance Power Plan | Performance | **Reversible in-app (Undo + JSON Backup)** | Saves previous active power scheme GUID (falls back to Balanced). |
| VBS / Hypervisor Launch Type | Performance | **Reversible in-app (Undo + JSON Backup)** | Saves `EnableVirtualizationBasedSecurity` & `bcdedit` value; reboot required. |
| Xbox Game DVR | Performance | **Reversible in-app (Undo + JSON Backup)** | Saves `GameDVR_Enabled` & `AllowGameDVR`. |
| Hibernation | Performance | **Reversible in-app (Undo + JSON Backup)** | Saves `HibernateEnabled`; runs `powercfg -h on/off`. |
| Mouse Acceleration | Performance | **Reversible in-app (Undo + JSON Backup)** | Saves `MouseSpeed`, `MouseThreshold1`, `MouseThreshold2` (`REG_SZ`). |
| Sticky Keys / Accessibility | Performance | **Reversible in-app (Undo + JSON Backup)** | Saves `StickyKeys`, `Keyboard Response`, and `ToggleKeys` flags. |
| Fullscreen Optimizations (FSO) | Performance | **Reversible in-app (Undo + JSON Backup)** | Saves `GameDVR_FSEBehaviorMode` & `GameDVR_HonorUserFSEBehaviorMode`. |
| `SysMain` (Superfetch) | Performance | **Reversible in-app (Undo + JSON Backup)** | Saves `SysMain` start type and restarts if previously automatic. |
| Network Throttling Index | Performance | **Reversible in-app (Undo + JSON Backup)** | Saves `NetworkThrottlingIndex` (`REG_DWORD`). |
| Cloudflare DNS (`1.1.1.1` / `1.0.0.1`) | Network | **Reversible in-app (Undo + JSON Backup)** | Saves static DNS or DHCP state per active adapter GUID. |
| Windows 11 Classic Context Menu | Appearance | **Reversible in-app (Undo + JSON Backup)** | Tracks CLSID key presence; removes created tree on Undo. Restart Explorer. |
| Hidden Files & Extensions | Appearance | **Reversible in-app (Undo + JSON Backup)** | Saves `Hidden` & `HideFileExt`. |
| Classic Photo Viewer (`HKCR`) | LTSC | **Reversible in-app (Undo + JSON Backup)** | Saves `jpegfile\shell\open\command` (`REG_EXPAND_SZ`). |
| Classic Notepad Guidance | Quick Tweaks | **Informational (No system changes)** | Opens Microsoft Store link for modern Notepad on request. |
| Microsoft Edge Uninstall | Quick Tweaks | **Restore-Point / Manual-only** | May break WebView2 / Windows features; reinstall manually if needed. |
| SMBv1 Disablement (DISM) | Network | **Restore-Point / Manual-only** | Re-enable via *Turn Windows features on or off* or DISM. |
| Selected UWP App Removal | Cleanup | **Restore-Point / Manual-only** | Confirmation prompt shown; reinstall removed apps via Microsoft Store. |
| DirectPlay / .NET 3.5 (DISM) | LTSC | **Restore-Point / Manual-only** | Toggle via *Turn Windows features on or off* or DISM. |
| WinGet Packages & Store Apps | Armory / LTSC | **Manual uninstall** | Remove via Windows Settings or `winget uninstall <id>`. |

> **Recommendation:** Always create a **System Restore Point** from the top of the Quick Tweaks tab before running destructive or feature-level operations.

---

## External Tools & SHA-256 Verification

Optional external installers are isolated in their own section of the **Armory** tab and are **completely separate from core Windows tweaks**. All metadata (version, official GitHub URL, and pinned SHA-256 digest) is centralized in [ExternalToolsManifest.cs](ExternalToolsManifest.cs) and enforced by [ExternalInstallerService.cs](ExternalInstallerService.cs).

| Tool | Type & Maintainer | Pinned Version | Official Release URL | Pinned SHA-256 |
| --- | --- | --- | --- | --- |
| **SplitWire-Turkey** | Third-party optional DPI tool (`cagritaskn`) | `1.5.7` | [SplitWire-Turkey-Setup-Windows-1.5.7.exe](https://github.com/cagritaskn/SplitWire-Turkey/releases/download/1.5.7/SplitWire-Turkey-Setup-Windows-1.5.7.exe) | `b1d2505b16164548048792e2da2ea2f9c22ce6ab7391354c125d4b3f98eb127b` |
| **SoundVibe** | Optional companion music player (`QT-DelayLess`) | `1.0` | [SoundVibe_Setup.exe](https://github.com/QT-DelayLess/SoundVibe/releases/download/1.0/SoundVibe_Setup.exe) | `c2f842911d2e4f63f95bf1e0d677e6ac44e3aaea57803ffe9ab8047ac071012a` |

**Fail-closed verification pipeline:**
1. Validates the pinned hash format (64 hex chars) and restricts download source to `https://github.com/...` (rejecting HTTP redirect downgrades and oversized payloads).
2. Downloads to a dedicated temp staging file under `%TEMP%\ChaosBoostTweaker\Staging\`.
3. Computes SHA-256 asynchronously off the UI thread and compares case-insensitively (exact match).
4. **Deletes the file and aborts** immediately on any mismatch—never executes unverified binaries.
5. Re-verifies the cached file's SHA-256 immediately before launching the installer, handles UAC cancellation (`Win32Exception` 1223) cleanly, and validates installer exit codes (`0`, `3010` reboot required, Inno Setup cancel codes `2`/`5`).

For **SplitWire-Turkey**, ChaosBoost does not activate any DPI bypass mode automatically; the user chooses the method inside SplitWire after installation.

### Verifying ChaosBoost Releases

Automated tag builds attach `ChaosBoostTweaker.exe`, `ChaosBoostTweaker-<tag>-win-x64.zip`, and `SHA256SUMS.txt` to each GitHub Release. Verify a downloaded release in PowerShell:

```powershell
Get-FileHash .\ChaosBoostTweaker.exe -Algorithm SHA256
Get-Content .\SHA256SUMS.txt
```

Compare the computed hash against the corresponding line in `SHA256SUMS.txt` before running.

---

## Requirements & Installation

- **OS:** Windows 10 or Windows 11 (64-bit)
- **Privileges:** Administrator (requested via `app.manifest` for registry, service, `powercfg`, `bcdedit`, and DISM operations)
- **Package Manager:** [WinGet (App Installer)](https://aka.ms/getwinget) — required only for Armory / LTSC package installs
- **Build Target:** `net8.0-windows` (WPF, `.NET 8.0 SDK` required only when building from source)

### Download Prebuilt Release

Download `ChaosBoostTweaker.exe` (or the `.zip` archive) and `SHA256SUMS.txt` from the [Releases](https://github.com/QT-DelayLess/ChaosBoost-Tweaker/releases) page. Release binaries are published as self-contained single-file `win-x64` executables, so no separate .NET runtime installation is required.

### Build from Source

```powershell
git clone https://github.com/QT-DelayLess/ChaosBoost-Tweaker.git
cd ChaosBoost-Tweaker
dotnet restore ChaosBoostTweaker.csproj
dotnet build ChaosBoostTweaker.csproj -c Release
```

To publish a self-contained single-file executable matching the release workflow:

```powershell
dotnet publish ChaosBoostTweaker.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:DebugType=none -p:DebugSymbols=false -o publish/win-x64
```

---

## Privacy & Telemetry

- **Zero developer telemetry:** ChaosBoost Tweaker does not collect or send analytics, usage metrics, or crash reports to the author.
- **Local storage paths:**
  - Log file: `%LocalAppData%\ChaosBoostTweaker\ChaosBoost_Log.txt`
  - Pre-change backup store: `%LocalAppData%\ChaosBoostTweaker\TweakBackups.json`
  - UI language preference: `%LocalAppData%\ChaosBoostTweaker\settings.json`
  - Verified external installer cache: `%LocalAppData%\ChaosBoostTweaker\Downloads\`
  - Temporary staging path: `%TEMP%\ChaosBoostTweaker\Staging\`
  - If `%LocalAppData%` is unavailable or read-only, logging and data files automatically fall back to `%TEMP%\ChaosBoostTweaker\`.
- **Network calls:** Strictly limited to user-triggered operations—WinGet package installs, optional DISM features (e.g., `.NET Framework 3.5`), and user-confirmed downloads of `SplitWire-Turkey` or `SoundVibe` from GitHub.

---

## Contributing & License

- **Author:** [QT-DelayLess](https://github.com/QT-DelayLess)
- **Contributions:** Bug reports, security disclosures, and pull requests are welcome via [Issues](https://github.com/QT-DelayLess/ChaosBoost-Tweaker/issues). Pull requests are automatically built on `windows-latest` with `/warnaserror`.
- **License:** Licensed under the [MIT License](LICENSE).
