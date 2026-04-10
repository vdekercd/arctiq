using Arctiq.API.Services.Crypto;
using Microsoft.Extensions.Configuration;

namespace Arctiq.API.Tests.Services.Crypto;

public class EncryptionServiceTests
{
    private const string TestKey = "AABBCCDDAABBCCDDAABBCCDDAABBCCDDAABBCCDDAABBCCDDAABBCCDDAABBCCDD";

    private static EncryptionService CreateService(string? masterKey = TestKey)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(masterKey is not null
                ? new[] { KeyValuePair.Create<string, string?>("ARCTIQ_MASTER_KEY", masterKey) }
                : [])
            .Build();

        return new EncryptionService(config);
    }

    [Fact]
    public void EncryptDecrypt_RoundTrips()
    {
        var svc = CreateService();
        var plaintext = "sk-abc123-super-secret-key";

        var encrypted = svc.Encrypt(plaintext);
        var decrypted = svc.Decrypt(encrypted);

        Assert.Equal(plaintext, decrypted);
    }

    [Fact]
    public void Encrypt_ProducesDifferentCiphertextEachTime()
    {
        var svc = CreateService();
        var plaintext = "same-input";

        var a = svc.Encrypt(plaintext);
        var b = svc.Encrypt(plaintext);

        Assert.NotEqual(a, b); // Different nonces
    }

    [Fact]
    public void Encrypt_OutputContainsNonceTagAndCiphertext()
    {
        var svc = CreateService();
        var plaintext = "test";

        var encrypted = svc.Encrypt(plaintext);

        // Layout: nonce(12) + tag(16) + ciphertext(N)
        Assert.True(encrypted.Length >= 12 + 16 + plaintext.Length);
    }

    [Fact]
    public void Decrypt_WithTamperedData_Throws()
    {
        var svc = CreateService();
        var encrypted = svc.Encrypt("secret");

        // Tamper with ciphertext
        encrypted[^1] ^= 0xFF;

        Assert.ThrowsAny<Exception>(() => svc.Decrypt(encrypted));
    }

    [Fact]
    public void Constructor_WithExplicitKey_UsesIt()
    {
        var hex = "AABBCCDDAABBCCDDAABBCCDDAABBCCDDAABBCCDDAABBCCDDAABBCCDDAABBCCDD";
        var svc = CreateService(masterKey: hex);

        var encrypted = svc.Encrypt("hello");
        var decrypted = svc.Decrypt(encrypted);

        Assert.Equal("hello", decrypted);
    }

    [Fact]
    public void Constructor_InvalidKeyLength_Throws()
    {
        Assert.Throws<InvalidOperationException>(() =>
            CreateService(masterKey: "AABB")); // too short
    }

    [Fact]
    public void Constructor_WithoutKey_Throws()
    {
        Assert.Throws<InvalidOperationException>(() =>
            CreateService(masterKey: null));
    }

    [Fact]
    public void EncryptDecrypt_EmptyString_RoundTrips()
    {
        var svc = CreateService();

        var encrypted = svc.Encrypt("");
        var decrypted = svc.Decrypt(encrypted);

        Assert.Equal("", decrypted);
    }

    [Fact]
    public void EncryptDecrypt_LongString_RoundTrips()
    {
        var svc = CreateService();
        var plaintext = new string('x', 10_000);

        var encrypted = svc.Encrypt(plaintext);
        var decrypted = svc.Decrypt(encrypted);

        Assert.Equal(plaintext, decrypted);
    }

    [Fact]
    public void Decrypt_WithDifferentKey_Fails()
    {
        var key1 = "AABBCCDDAABBCCDDAABBCCDDAABBCCDDAABBCCDDAABBCCDDAABBCCDDAABBCCDD";
        var key2 = "1122334411223344112233441122334411223344112233441122334411223344";

        var svc1 = CreateService(masterKey: key1);
        var svc2 = CreateService(masterKey: key2);

        var encrypted = svc1.Encrypt("secret");

        Assert.ThrowsAny<Exception>(() => svc2.Decrypt(encrypted));
    }
}
