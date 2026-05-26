using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;

namespace CodexBar.Core.Storage;

[SupportedOSPlatform("windows")]
public static class DpapiHelper
{
    public static byte[] Encrypt(string plaintext)
    {
        var bytes = Encoding.UTF8.GetBytes(plaintext);
        return ProtectedData.Protect(bytes, null, DataProtectionScope.CurrentUser);
    }

    public static string Decrypt(byte[] encrypted)
    {
        var bytes = ProtectedData.Unprotect(encrypted, null, DataProtectionScope.CurrentUser);
        return Encoding.UTF8.GetString(bytes);
    }
}
