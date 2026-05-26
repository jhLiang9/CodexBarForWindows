using System.Runtime.Versioning;

namespace CodexBar.Cookies;

/// <summary>
/// Imports cookies from Google Chrome.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class ChromeCookieImporter : ChromiumCookieImporterBase
{
    private static readonly string UserDataDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Google", "Chrome", "User Data");

    protected override string CookieDatabasePath => Path.Combine(UserDataDir, "Default", "Cookies");

    protected override string LocalStatePath => Path.Combine(UserDataDir, "Local State");
}
