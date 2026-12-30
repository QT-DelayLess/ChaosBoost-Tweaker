using System.Collections.Generic;

namespace ChaosBoostTweaker
{
    public sealed record ExternalToolSpec(
        string Id,
        string DisplayName,
        string Author,
        string Version,
        bool IsThirdParty,
        string DownloadUrl,
        string FileName,
        string ExpectedSha256,
        string ApproximateSizeLabel,
        long MaxAllowedBytes,
        string? SilentInstallArguments,
        bool PostInstallLaunchSupported,
        string RepositoryUrl);

    /// <summary>
    /// Single source of truth for pinned external installer metadata and SHA-256 digests.
    /// Update DownloadUrl, Version, and ExpectedSha256 together when bumping any external release.
    /// </summary>
    public static class ExternalToolsManifest
    {
        public static readonly ExternalToolSpec SplitWireTurkey = new(
            Id: "splitwire-turkey",
            DisplayName: "SplitWire-Turkey",
            Author: "cagritaskn",
            Version: "1.5.7",
            IsThirdParty: true,
            DownloadUrl: "https://github.com/cagritaskn/SplitWire-Turkey/releases/download/1.5.7/SplitWire-Turkey-Setup-Windows-1.5.7.exe",
            FileName: "SplitWire-Turkey-Setup-Windows-1.5.7.exe",
            ExpectedSha256: "b1d2505b16164548048792e2da2ea2f9c22ce6ab7391354c125d4b3f98eb127b",
            ApproximateSizeLabel: "~173 MB",
            MaxAllowedBytes: 400L * 1024 * 1024,
            SilentInstallArguments: "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP-",
            PostInstallLaunchSupported: true,
            RepositoryUrl: "https://github.com/cagritaskn/SplitWire-Turkey");

        public static readonly ExternalToolSpec SoundVibe = new(
            Id: "soundvibe",
            DisplayName: "SoundVibe",
            Author: "QT-DelayLess",
            Version: "1.0",
            IsThirdParty: false,
            DownloadUrl: "https://github.com/QT-DelayLess/SoundVibe/releases/download/1.0/SoundVibe_Setup.exe",
            FileName: "SoundVibe_Setup.exe",
            ExpectedSha256: "c2f842911d2e4f63f95bf1e0d677e6ac44e3aaea57803ffe9ab8047ac071012a",
            ApproximateSizeLabel: "~48 MB",
            MaxAllowedBytes: 250L * 1024 * 1024,
            SilentInstallArguments: null,
            PostInstallLaunchSupported: false,
            RepositoryUrl: "https://github.com/QT-DelayLess/SoundVibe");

        public static IReadOnlyList<ExternalToolSpec> All { get; } = new[]
        {
            SplitWireTurkey,
            SoundVibe
        };
    }
}
