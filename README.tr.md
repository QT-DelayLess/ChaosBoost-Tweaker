🌐 [English](README.md) | **Türkçe**

# ChaosBoost Tweaker

[![.NET](https://img.shields.io/badge/.NET-8.0%20(net8.0--windows)-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Platform](https://img.shields.io/badge/Windows-10%20%2F%2011%20(x64)-0078D4?logo=windows&logoColor=white)](https://www.microsoft.com/windows)
[![License](https://img.shields.io/github/license/QT-DelayLess/ChaosBoost-Tweaker)](https://github.com/QT-DelayLess/ChaosBoost-Tweaker)
[![Latest Release](https://img.shields.io/github/v/release/QT-DelayLess/ChaosBoost-Tweaker?include_prereleases&sort=semver)](https://github.com/QT-DelayLess/ChaosBoost-Tweaker/releases)
[![Build & Release](https://github.com/QT-DelayLess/ChaosBoost-Tweaker/actions/workflows/build-release.yml/badge.svg)](https://github.com/QT-DelayLess/ChaosBoost-Tweaker/actions/workflows/build-release.yml)

Windows 10/11 sistem ayarlarını tek arayüzden yönetmek, WinGet ile günlük uygulamaları kurmak ve isteğe bağlı harici araçları **SHA-256 doğrulamalı** olarak indirmek için geliştirilmiş C# / WPF masaüstü aracı.

> **Dil Desteği:** Sol menüde anlık çalışan yerleşik **`EN | TR`** dil değiştirici bulunur. İlk açılışta Windows arayüz dilini otomatik algılar (`tr` → Türkçe, aksi halde İngilizce) ve tercihinizi `settings.json` dosyasına kaydeder.

---

## Genel Bakış

ChaosBoost Tweaker; kayıt defteri politikaları, Windows hizmetleri, güç planları, isteğe bağlı DISM özellikleri ve WinGet paket kurulumlarını otomatik durum yedeği ve yerel günlükleme ile tek panelde toplar.

**Neleri *vadetmez*?**
- Her donanımda veya Windows sürümünde FPS artışı, ping düşüşü ya da evrensel gecikme azalması **garanti etmez**.
- Kullanıcı onayı olmadan sistem ayarlarını değiştirmez, üçüncü taraf yazılım kurmaz veya DPI aracı etkinleştirmez.
- Edge kaldırma, UWP kaldırma veya DISM özellik değişiklikleri gibi geri alınması sistem düzeyinde olan işlemlerde tek tıkla geri alma **vadetmez**; bunların kapsamı aşağıda açıkça ayrılmıştır.

<p align="center">
  <img src="docs/screenshots/quick-tweaks-tr.png" alt="ChaosBoost Tweaker — Hızlı Ayarlar (Türkçe Arayüz)" width="880" />
</p>

---

## Ekran Görüntüleri

| Performans & Ağ | Cephanelik (WinGet & Harici Araçlar) | LTSC Modülleri |
| :---: | :---: | :---: |
| ![Performans & Ağ](docs/screenshots/performance-tr.png) | ![Cephanelik](docs/screenshots/armory-tr.png) | ![LTSC Modülleri](docs/screenshots/ltsc-tr.png) |

---

## Özellikler

| Sekme | Kapsam |
| --- | --- |
| **Hızlı Ayarlar** | Sistem Geri Yükleme Noktası oluşturma; telemetri (`AllowTelemetry` + `DiagTrack`), Başlat menüsü Bing araması, Cortana, Reklam Kimliği (Ad ID), Windows Hata Bildirimi (WER), Konum ilkesi ve Windows Update (`NoAutoUpdate` + `wuauserv`) yönetimi; Klasik Not Defteri bilgilendirmesi; isteğe bağlı Edge kaldırma denemesi; Explorer yeniden başlatma. |
| **Performans & Ağ** | Nihai Performans güç planı, VBS / `hypervisorlaunchtype`, Xbox Game DVR, Hazırda Bekletme (`powercfg -h`), Fare İvmesi, Yapışkan Tuşlar ve erişilebilirlik kısayolları, Tam Ekran İyileştirmeleri (FSO), `SysMain`, `NetworkThrottlingIndex`, Cloudflare DNS (`1.1.1.1` / `1.0.0.1`), SMBv1 kapatma (DISM), Windows 11 klasik sağ tık menüsü, gizli dosyalar ve uzantılar, seçili UWP uygulamalarını kaldırma. |
| **Cephanelik** | Çalışma zamanı bileşenleri (VC++ 2015+ x64/x86, DirectX), arşiv araçları (7-Zip, WinRAR), hafif yardımcılar (Notepad++, Everything, SumatraPDF, ShareX, ImageGlass), medya (VLC, Spotify), iletişim/internet (Discord, Telegram, qBittorrent), geliştirici araçları (Git, VS Code, PowerToys) için sessiz **WinGet** kurulumu ve tek tıkla **Temel Paket** (7-Zip, Notepad++, Everything, VLC). Ayrıca açıkça ayrılmış, **SHA-256 doğrulamalı isteğe bağlı harici araçlar** bölümü içerir. |
| **LTSC Modülleri** | Xbox Oyun Hizmetleri, Microsoft Store (`wsreset -i`), modern Hesap Makinesi & Ekran Alıntısı Aracı, HEVC/VP9 medya uzantıları, Klasik Fotoğraf Görüntüleyici ilişkilendirmesi, DirectPlay (DISM) ve .NET Framework 3.5 (DISM). |

---

## Geri Alma ve Güvenlik Matrisi

Geri alınabilir ayarlarda ilk değişiklikten önce **mevcut sistem durumu** otomatik olarak `%LocalAppData%\ChaosBoostTweaker\TweakBackups.json` dosyasına kaydedilir (`%LocalAppData%` yazılamıyorsa `%TEMP%\ChaosBoostTweaker\` kullanılır). **GERİ AL** düğmesine basıldığında sabit varsayılanlara körü körüne dönmek yerine kaydedilen kayıt defteri değerleri, veri türleri, eksik-değer durumu, servis başlangıç türü, güç planı GUID'i, `hypervisorlaunchtype` veya bağdaştırıcı bazlı DNS yapılandırması geri yüklenir.

| Ayar / İşlem | Sekme | Geri Alma Sınıfı | Not |
| --- | --- | --- | --- |
| Telemetri & `DiagTrack` | Hızlı Ayarlar | **Uygulama içi geri alınabilir (JSON Yedekli)** | `AllowTelemetry` ve `DiagTrack` başlangıç türünü saklar. |
| Başlat Menüsü Bing Araması | Hızlı Ayarlar | **Uygulama içi geri alınabilir (JSON Yedekli)** | `BingSearchEnabled` ve `DisableSearchBoxSuggestions` değerlerini saklar. |
| Cortana İlkesi | Hızlı Ayarlar | **Uygulama içi geri alınabilir (JSON Yedekli)** | `AllowCortana` değerini saklar. |
| Reklam Kimliği (Ad ID) | Hızlı Ayarlar | **Uygulama içi geri alınabilir (JSON Yedekli)** | `AdvertisingInfo\Enabled` değerini saklar. |
| Windows Hata Bildirimi (WER) | Hızlı Ayarlar | **Uygulama içi geri alınabilir (JSON Yedekli)** | `WER\Disabled` değerini saklar. |
| Konum İlkesi | Hızlı Ayarlar | **Uygulama içi geri alınabilir (JSON Yedekli)** | `DisableLocation` değerini saklar. |
| Windows Update (`wuauserv`) | Hızlı Ayarlar | **Uygulama içi geri alınabilir (JSON Yedekli)** | `NoAutoUpdate` ve `wuauserv` başlangıç türünü saklar; onay ister. |
| Nihai Performans Güç Planı | Performans | **Uygulama içi geri alınabilir (JSON Yedekli)** | Önceki aktif güç planı GUID'ini saklar (yedek yoksa Dengeli'ye döner). |
| VBS / Hypervisor Launch Type | Performans | **Uygulama içi geri alınabilir (JSON Yedekli)** | `EnableVirtualizationBasedSecurity` ve `bcdedit` değerini saklar; yeniden başlatma gerekir. |
| Xbox Game DVR | Performans | **Uygulama içi geri alınabilir (JSON Yedekli)** | `GameDVR_Enabled` ve `AllowGameDVR` değerlerini saklar. |
| Hazırda Bekletme (Hibernate) | Performans | **Uygulama içi geri alınabilir (JSON Yedekli)** | `HibernateEnabled` değerini saklar; `powercfg -h on/off` çalıştırır. |
| Fare İvmesi | Performans | **Uygulama içi geri alınabilir (JSON Yedekli)** | `MouseSpeed`, `MouseThreshold1`, `MouseThreshold2` (`REG_SZ`) değerlerini saklar. |
| Yapışkan Tuşlar / Erişilebilirlik | Performans | **Uygulama içi geri alınabilir (JSON Yedekli)** | `StickyKeys`, `Keyboard Response` ve `ToggleKeys` bayraklarını saklar. |
| Tam Ekran İyileştirmeleri (FSO) | Performans | **Uygulama içi geri alınabilir (JSON Yedekli)** | `GameDVR_FSEBehaviorMode` ve `GameDVR_HonorUserFSEBehaviorMode` değerlerini saklar. |
| `SysMain` (Superfetch) | Performans | **Uygulama içi geri alınabilir (JSON Yedekli)** | `SysMain` başlangıç türünü saklar; otomatikse yeniden başlatır. |
| Network Throttling Index | Performans | **Uygulama içi geri alınabilir (JSON Yedekli)** | `NetworkThrottlingIndex` (`REG_DWORD`) değerini saklar. |
| Cloudflare DNS (`1.1.1.1` / `1.0.0.1`) | Ağ | **Uygulama içi geri alınabilir (JSON Yedekli)** | Aktif bağdaştırıcı bazında önceki statik DNS veya DHCP durumunu saklar. |
| Windows 11 Klasik Sağ Tık Menüsü | Görünüm | **Uygulama içi geri alınabilir (JSON Yedekli)** | CLSID anahtar varlığını kaydeder; geri alırken oluşturulan ağacı siler. Explorer yenilenmelidir. |
| Gizli Dosyalar ve Uzantılar | Görünüm | **Uygulama içi geri alınabilir (JSON Yedekli)** | `Hidden` ve `HideFileExt` değerlerini saklar. |
| Klasik Fotoğraf Görüntüleyici (`HKCR`) | LTSC | **Uygulama içi geri alınabilir (JSON Yedekli)** | `jpegfile\shell\open\command` (`REG_EXPAND_SZ`) değerini saklar. |
| Klasik Not Defteri Hakkında | Hızlı Ayarlar | **Bilgilendirme (Değişiklik yapmaz)** | İstenirse modern Not Defteri için Microsoft Store sayfasını açar. |
| Microsoft Edge Kaldırma | Hızlı Ayarlar | **Geri Yükleme Noktası / Manuel** | WebView2 ve bazı Windows bileşenlerini etkileyebilir; gerekirse elle yeniden kurulur. |
| SMBv1 Kapatma (DISM) | Ağ | **Geri Yükleme Noktası / Manuel** | *Windows Özelliklerini Aç/Kapat* veya DISM üzerinden geri açılır. |
| Seçili UWP Uygulama Kaldırma | Temizlik | **Geri Yükleme Noktası / Manuel** | Onay penceresi gösterir; kaldırılan uygulamalar Microsoft Store'dan geri kurulur. |
| DirectPlay / .NET 3.5 (DISM) | LTSC | **Geri Yükleme Noktası / Manuel** | *Windows Özelliklerini Aç/Kapat* veya DISM üzerinden yönetilir. |
| WinGet Paketleri & Store Uygulamaları | Cephanelik / LTSC | **Manuel kaldırma** | Windows Ayarları veya `winget uninstall <id>` ile kaldırılır. |

> **Öneri:** Riskli veya sistem özelliği düzeyindeki işlemleri uygulamadan önce Hızlı Ayarlar sekmesinin üst kısmından mutlaka bir **Sistem Geri Yükleme Noktası** oluşturun.

---

## Harici Araçlar ve SHA-256 Doğrulaması

İsteğe bağlı harici kurulumlar **Cephanelik** sekmesinde çekirdek Windows ayarlarından ayrı bir bölümde sunulur. Tüm meta veriler (sürüm, resmi GitHub bağlantısı ve sabit SHA-256 özeti) tek merkez olan [ExternalToolsManifest.cs](ExternalToolsManifest.cs) dosyasında tutulur ve [ExternalInstallerService.cs](ExternalInstallerService.cs) tarafından zorunlu kılınır.

| Araç | Tür & Geliştirici | Sabit Sürüm | Resmi Sürüm Bağlantısı | Sabit SHA-256 |
| --- | --- | --- | --- | --- |
| **SplitWire-Turkey** | Üçüncü taraf isteğe bağlı DPI aracı (`cagritaskn`) | `1.5.7` | [SplitWire-Turkey-Setup-Windows-1.5.7.exe](https://github.com/cagritaskn/SplitWire-Turkey/releases/download/1.5.7/SplitWire-Turkey-Setup-Windows-1.5.7.exe) | `b1d2505b16164548048792e2da2ea2f9c22ce6ab7391354c125d4b3f98eb127b` |
| **SoundVibe** | İsteğe bağlı eşlikçi müzik oynatıcı (`QT-DelayLess`) | `1.0` | [SoundVibe_Setup.exe](https://github.com/QT-DelayLess/SoundVibe/releases/download/1.0/SoundVibe_Setup.exe) | `c2f842911d2e4f63f95bf1e0d677e6ac44e3aaea57803ffe9ab8047ac071012a` |

**Fail-closed doğrulama akışı:**
1. Sabit SHA-256 biçimini (64 hex karakter) doğrular ve yalnızca `https://github.com/...` kaynağından indirmeye izin verir (HTTPS dışı yönlendirme ve aşırı büyük dosyalar reddedilir).
2. Dosyayı `%TEMP%\ChaosBoostTweaker\Staging\` altında geçici bir yola indirir.
3. Arayüzü dondurmadan asenkron olarak SHA-256 hesaplar ve büyük/küçük harf duyarsız tam eşleşme arar.
4. Uyuşmazlık durumunda **dosyayı anında siler ve işlemi iptal eder**; doğrulanmamış hiçbir dosya çalıştırılmaz.
5. Kurulumu başlatmadan hemen önce dosyayı yeniden doğrular, UAC iptalini (`Win32Exception` 1223) ayrı yönetir ve çıkış kodlarını (`0`, yeniden başlatma için `3010`, Inno Setup iptal kodları `2`/`5`) denetler.

**SplitWire-Turkey** için ChaosBoost hiçbir DPI yöntemini otomatik etkinleştirmez; kurulum sonrası yöntem seçimi doğrudan SplitWire arayüzünden kullanıcı tarafından yapılır.

### ChaosBoost Sürümlerini Doğrulama

Otomatik etiket (`v*`) derlemeleri GitHub Release sayfasına `ChaosBoostTweaker.exe`, `ChaosBoostTweaker-<etiket>-win-x64.zip` ve `SHA256SUMS.txt` dosyalarını ekler. İndirdiğiniz dosyayı PowerShell ile doğrulayabilirsiniz:

```powershell
Get-FileHash .\ChaosBoostTweaker.exe -Algorithm SHA256
Get-Content .\SHA256SUMS.txt
```

Çıkan özet değerini çalıştırmadan önce `SHA256SUMS.txt` içindeki ilgili satırla karşılaştırın.

---

## Gereksinimler ve Kurulum

- **İşletim Sistemi:** Windows 10 veya Windows 11 (64-bit)
- **Yetki:** Yönetici izni (kayıt defteri, hizmetler, `powercfg`, `bcdedit` ve DISM işlemleri için `app.manifest` üzerinden istenir)
- **Paket Yöneticisi:** [WinGet (Uygulama Yükleyicisi)](https://aka.ms/getwinget) — yalnızca Cephanelik / LTSC paket kurulumları için gerekir
- **Hedef Çatı:** `net8.0-windows` (kaynak koddan derlemek için `.NET 8.0 SDK` gerekir)

### Hazır Sürümü İndirme

[Releases](https://github.com/QT-DelayLess/ChaosBoost-Tweaker/releases) sayfasından `ChaosBoostTweaker.exe` (veya `.zip` arşivini) ve `SHA256SUMS.txt` dosyasını indirin. Sürüm dosyaları *self-contained* tek dosya `win-x64` olarak paketlendiğinden ayrıca .NET çalışma zamanı kurmanız gerekmez.

### Kaynak Koddan Derleme

```powershell
git clone https://github.com/QT-DelayLess/ChaosBoost-Tweaker.git
cd ChaosBoost-Tweaker
dotnet restore ChaosBoostTweaker.csproj
dotnet build ChaosBoostTweaker.csproj -c Release
```

Sürüm iş akışıyla birebir aynı tek dosyalık çalıştırılabilir çıktıyı üretmek için:

```powershell
dotnet publish ChaosBoostTweaker.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:DebugType=none -p:DebugSymbols=false -o publish/win-x64
```

---

## Gizlilik ve Telemetri

- **Sıfır geliştirici telemetrisi:** ChaosBoost Tweaker geliştiriciye kullanım verisi, analitik veya çökme raporu göndermez.
- **Yerel veri yolları:**
  - Günlük dosyası: `%LocalAppData%\ChaosBoostTweaker\ChaosBoost_Log.txt`
  - Otomatik yedek dosyası: `%LocalAppData%\ChaosBoostTweaker\TweakBackups.json`
  - Arayüz dili tercihi: `%LocalAppData%\ChaosBoostTweaker\settings.json`
  - Doğrulanmış kurulum önbelleği: `%LocalAppData%\ChaosBoostTweaker\Downloads\`
  - Geçici indirme alanı: `%TEMP%\ChaosBoostTweaker\Staging\`
  - `%LocalAppData%` yazılamaz veya erişilemezse günlük ve veri dosyaları otomatik olarak `%TEMP%\ChaosBoostTweaker\` klasörüne yönlenir.
- **Ağ bağlantıları:** Yalnızca kullanıcı tarafından tetiklenen işlemlerle sınırlıdır (WinGet kurulumları, `.NET Framework 3.5` gibi DISM özellikleri ve onaylanan `SplitWire-Turkey` / `SoundVibe` GitHub indirmeleri).

---

## Katkıda Bulunma ve Lisans

- **Geliştirici:** [QT-DelayLess](https://github.com/QT-DelayLess)
- **Katkı:** Hata bildirimi, güvenlik önerileri ve pull request'ler için [Issues](https://github.com/QT-DelayLess/ChaosBoost-Tweaker/issues) sayfasını kullanabilirsiniz. Pull request'ler `windows-latest` üzerinde `/warnaserror` ile otomatik derlenir.
- **Lisans:** [MIT Lisansı](LICENSE) altında lisanslanmıştır.
