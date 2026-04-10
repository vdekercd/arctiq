using System.Security.Cryptography;
using System.Text;

namespace Arctiq.API.Services.Crypto;

public sealed class EncryptionService
{
    private const int NonceSize = 12;
    private const int TagSize = 16;

    private readonly byte[] _masterKey;

    public EncryptionService(IConfiguration configuration)
    {
        var hex = configuration["ARCTIQ_MASTER_KEY"];
        if (string.IsNullOrEmpty(hex))
        {
            throw new InvalidOperationException(
                "ARCTIQ_MASTER_KEY must be configured (64 hex chars / 32 bytes). " +
                "Generate one with: openssl rand -hex 32");
        }

        _masterKey = Convert.FromHexString(hex);
        if (_masterKey.Length != 32)
            throw new InvalidOperationException("ARCTIQ_MASTER_KEY must be 32 bytes (64 hex chars).");
    }

    public byte[] Encrypt(string plaintext)
    {
        var plaintextBytes = Encoding.UTF8.GetBytes(plaintext);
        var nonce = new byte[NonceSize];
        RandomNumberGenerator.Fill(nonce);

        var ciphertext = new byte[plaintextBytes.Length];
        var tag = new byte[TagSize];

        using var aes = new AesGcm(_masterKey, TagSize);
        aes.Encrypt(nonce, plaintextBytes, ciphertext, tag);

        // Layout: [nonce (12)] [tag (16)] [ciphertext (N)]
        var result = new byte[NonceSize + TagSize + ciphertext.Length];
        nonce.CopyTo(result, 0);
        tag.CopyTo(result, NonceSize);
        ciphertext.CopyTo(result, NonceSize + TagSize);
        return result;
    }

    public string Decrypt(byte[] payload)
    {
        var nonce = payload.AsSpan(0, NonceSize);
        var tag = payload.AsSpan(NonceSize, TagSize);
        var ciphertext = payload.AsSpan(NonceSize + TagSize);

        var plaintext = new byte[ciphertext.Length];
        using var aes = new AesGcm(_masterKey, TagSize);
        aes.Decrypt(nonce, ciphertext, tag, plaintext);
        return Encoding.UTF8.GetString(plaintext);
    }
}
