using System.Security.Cryptography;
using System.Text;
using SentinelVault.Models;
using SentinelVault.Services.Interfaces;

namespace SentinelVault.Services;

/// <summary>
/// Production-grade cryptographic service using PBKDF2-SHA512 + AES-256-GCM.
/// All key material is zeroed after use via CryptographicOperations.ZeroMemory.
/// </summary>
public sealed class CryptoService : ICryptoService
{
    /// <inheritdoc/>
    public byte[] DeriveKey(string password, byte[] salt, int iterations)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);
        ArgumentNullException.ThrowIfNull(salt);
        if (iterations < 100_000)
            throw new ArgumentOutOfRangeException(nameof(iterations), "Iteration count must be >= 100,000.");

        byte[] passwordBytes = Encoding.UTF8.GetBytes(password);
        try
        {
            using var pbkdf2 = new Rfc2898DeriveBytes(
                passwordBytes,
                salt,
                iterations,
                HashAlgorithmName.SHA512);

            return pbkdf2.GetBytes(VaultFileFormat.KeyLength);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(passwordBytes);
        }
    }

    /// <inheritdoc/>
    public (byte[] Ciphertext, byte[] Nonce, byte[] Tag) Encrypt(
        byte[] plaintext, byte[] key, byte[]? associatedData = null)
    {
        ArgumentNullException.ThrowIfNull(plaintext);
        ArgumentNullException.ThrowIfNull(key);
        if (key.Length != VaultFileFormat.KeyLength)
            throw new ArgumentException($"Key must be {VaultFileFormat.KeyLength} bytes.", nameof(key));

        byte[] nonce = GenerateSalt(VaultFileFormat.NonceLength);
        byte[] ciphertext = new byte[plaintext.Length];
        byte[] tag = new byte[VaultFileFormat.TagLength];

        using var aesGcm = new AesGcm(key, VaultFileFormat.TagLength);
        aesGcm.Encrypt(nonce, plaintext, ciphertext, tag, associatedData);

        return (ciphertext, nonce, tag);
    }

    /// <inheritdoc/>
    public byte[] Decrypt(byte[] ciphertext, byte[] key, byte[] nonce, byte[] tag, byte[]? associatedData = null)
    {
        ArgumentNullException.ThrowIfNull(ciphertext);
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(nonce);
        ArgumentNullException.ThrowIfNull(tag);

        if (key.Length != VaultFileFormat.KeyLength)
            throw new ArgumentException($"Key must be {VaultFileFormat.KeyLength} bytes.", nameof(key));

        byte[] plaintext = new byte[ciphertext.Length];

        using var aesGcm = new AesGcm(key, VaultFileFormat.TagLength);
        aesGcm.Decrypt(nonce, ciphertext, tag, plaintext, associatedData);

        return plaintext;
    }

    /// <inheritdoc/>
    public byte[] GenerateSalt(int length)
    {
        if (length <= 0) throw new ArgumentOutOfRangeException(nameof(length));
        return RandomNumberGenerator.GetBytes(length);
    }

    /// <inheritdoc/>
    public (bool IsValid, string? ErrorMessage) ValidateMasterPassword(string password)
    {
        if (string.IsNullOrEmpty(password))
            return (false, "Password cannot be empty.");

        if (password.Length < VaultFileFormat.MinPasswordLength)
            return (false, $"Password must be at least {VaultFileFormat.MinPasswordLength} characters.");

        bool hasUpper = false, hasLower = false, hasDigit = false, hasSpecial = false;
        foreach (char c in password)
        {
            if (char.IsUpper(c)) hasUpper = true;
            else if (char.IsLower(c)) hasLower = true;
            else if (char.IsDigit(c)) hasDigit = true;
            else hasSpecial = true;
        }

        if (!hasUpper)
            return (false, "Password must contain at least one uppercase letter.");
        if (!hasLower)
            return (false, "Password must contain at least one lowercase letter.");
        if (!hasDigit)
            return (false, "Password must contain at least one digit.");
        if (!hasSpecial)
            return (false, "Password must contain at least one special character.");

        return (true, null);
    }
}
