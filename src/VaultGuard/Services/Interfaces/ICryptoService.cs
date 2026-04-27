namespace SentinelVault.Services.Interfaces;

/// <summary>
/// Provides cryptographic operations: key derivation, encryption, decryption.
/// </summary>
public interface ICryptoService
{
    /// <summary>
    /// Derives a 256-bit key from a password using PBKDF2.
    /// </summary>
    byte[] DeriveKey(string password, byte[] salt, int iterations);

    /// <summary>
    /// Encrypts plaintext using AES-256-GCM.
    /// </summary>
    /// <param name="plaintext">Data to encrypt.</param>
    /// <param name="key">256-bit encryption key.</param>
    /// <param name="associatedData">Additional authenticated data (header bytes).</param>
    /// <returns>Tuple of (ciphertext, nonce, tag).</returns>
    (byte[] Ciphertext, byte[] Nonce, byte[] Tag) Encrypt(byte[] plaintext, byte[] key, byte[]? associatedData = null);

    /// <summary>
    /// Decrypts ciphertext using AES-256-GCM.
    /// </summary>
    byte[] Decrypt(byte[] ciphertext, byte[] key, byte[] nonce, byte[] tag, byte[]? associatedData = null);

    /// <summary>
    /// Generates a cryptographically random salt.
    /// </summary>
    byte[] GenerateSalt(int length);

    /// <summary>
    /// Validates master password strength requirements.
    /// </summary>
    (bool IsValid, string? ErrorMessage) ValidateMasterPassword(string password);
}
