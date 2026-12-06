using System.Security.Cryptography;
using System.Text;
using MedTax.Application.Abstractions.Security;
using Microsoft.Extensions.Options;

namespace MedTax.Infrastructure.Security;

public sealed class AesGcmSecretProtector(IOptions<CnicProtectionOptions> options) : ICnicProtector
{
    private const int NonceSize = 12;
    private const int TagSize = 16;

    public byte[]? Protect(string? plaintext)
    {
        if (string.IsNullOrWhiteSpace(plaintext))
            return null;

        var key = GetKey();
        var plain = Encoding.UTF8.GetBytes(plaintext);
        var nonce = new byte[NonceSize];
        RandomNumberGenerator.Fill(nonce);
        var cipher = new byte[plain.Length];
        var tag = new byte[TagSize];
        using var aes = new AesGcm(key, TagSize);
        aes.Encrypt(nonce, plain, cipher, tag);

        var packed = new byte[NonceSize + cipher.Length + TagSize];
        Buffer.BlockCopy(nonce, 0, packed, 0, NonceSize);
        Buffer.BlockCopy(cipher, 0, packed, NonceSize, cipher.Length);
        Buffer.BlockCopy(tag, 0, packed, NonceSize + cipher.Length, TagSize);
        CryptographicOperations.ZeroMemory(plain);
        return packed;
    }

    public string? Unprotect(byte[]? ciphertext)
    {
        if (ciphertext is null || ciphertext.Length == 0)
            return null;
        if (ciphertext.Length < NonceSize + TagSize)
            throw new InvalidOperationException("at_rest_ciphertext_invalid");

        var key = GetKey();
        var nonce = ciphertext.AsSpan(0, NonceSize);
        var tag = ciphertext.AsSpan(ciphertext.Length - TagSize, TagSize);
        var cipher = ciphertext.AsSpan(NonceSize, ciphertext.Length - NonceSize - TagSize);
        var plain = new byte[cipher.Length];
        using var aes = new AesGcm(key, TagSize);
        aes.Decrypt(nonce, cipher, tag, plain);
        var text = Encoding.UTF8.GetString(plain);
        CryptographicOperations.ZeroMemory(plain);
        return text;
    }

    private byte[] GetKey()
    {
        var b64 = options.Value.KeyBase64;
        if (string.IsNullOrWhiteSpace(b64))
            throw new InvalidOperationException("at_rest_encryption_key_missing");

        var key = Convert.FromBase64String(b64);
        if (key.Length != 32)
            throw new InvalidOperationException("at_rest_encryption_key_must_be_32_bytes");
        return key;
    }
}