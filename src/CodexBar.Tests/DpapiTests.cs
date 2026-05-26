using CodexBar.Core.Storage;

namespace CodexBar.Tests;

public class DpapiTests
{
    [Fact]
    public void EncryptDecrypt_RoundTrips()
    {
        var plaintext = "my-secret-api-key-12345";

        var encrypted = DpapiHelper.Encrypt(plaintext);
        Assert.NotEmpty(encrypted);

        var decrypted = DpapiHelper.Decrypt(encrypted);
        Assert.Equal(plaintext, decrypted);
    }

    [Fact]
    public void Encrypt_ProducesDifferentCipherText()
    {
        var plaintext = "same-input";

        var enc1 = DpapiHelper.Encrypt(plaintext);
        var enc2 = DpapiHelper.Encrypt(plaintext);

        // DPAPI uses entropy, so ciphertext should differ
        Assert.NotEqual(enc1, enc2);
        Assert.Equal(DpapiHelper.Decrypt(enc1), DpapiHelper.Decrypt(enc2));
    }
}
