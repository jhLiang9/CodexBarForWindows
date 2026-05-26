using System.Runtime.Versioning;

namespace CodexBar.Cookies;

/// <summary>
/// Imports cookies from Microsoft Edge.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class EdgeCookieImporter : ChromiumCookieImporterBase
{
    private static readonly string UserDataDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Microsoft", "Edge", "User Data");

    protected override string CookieDatabasePath => Path.Combine(UserDataDir, "Default", "Cookies");

    protected override string LocalStatePath => Path.Combine(UserDataDir, "Local State");
}
