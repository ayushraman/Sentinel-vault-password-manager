namespace SentinelVault.Models;

/// <summary>
/// Defines the binary vault file format constants and header structure.
/// 
/// Layout:
///   [4] Magic "VGRD"
///   [2] Format version (uint16 LE)
///   [1] KDF algorithm ID
///   [1] Encryption algorithm ID
///   [4] Iteration count (int32 LE)
///   [2] Salt length (uint16 LE)
///   [N] Salt bytes
///   [2] Nonce length (uint16 LE)
///   [N] Nonce bytes
///   [2] Tag length (uint16 LE)
///   [N] Tag bytes
///   [4] Payload length (int32 LE)
///   [N] Encrypted payload
/// </summary>
public static class VaultFileFormat
{
    /// <summary>Magic bytes: "VGRD" (SentinelVault)</summary>
    public static readonly byte[] MagicBytes = { 0x56, 0x47, 0x52, 0x44 };

    /// <summary>Current file format version.</summary>
    public const ushort CurrentVersion = 1;

    /// <summary>KDF Algorithm IDs</summary>
    public const byte KdfPbkdf2Sha512 = 1;

    /// <summary>Encryption Algorithm IDs</summary>
    public const byte EncAes256Gcm = 1;

    /// <summary>Default PBKDF2 iteration count.</summary>
    public const int DefaultIterations = 600_000;

    /// <summary>Salt length in bytes.</summary>
    public const int SaltLength = 32;

    /// <summary>AES-GCM nonce length in bytes.</summary>
    public const int NonceLength = 12;

    /// <summary>AES-GCM authentication tag length in bytes.</summary>
    public const int TagLength = 16;

    /// <summary>AES-256 key length in bytes.</summary>
    public const int KeyLength = 32;

    /// <summary>Minimum master password length.</summary>
    public const int MinPasswordLength = 12;
}

/// <summary>
/// Parsed header from a vault file.
/// </summary>
public sealed class VaultFileHeader
{
    public ushort Version { get; set; }
    public byte KdfAlgorithm { get; set; }
    public byte EncAlgorithm { get; set; }
    public int Iterations { get; set; }
    public byte[] Salt { get; set; } = Array.Empty<byte>();
    public byte[] Nonce { get; set; } = Array.Empty<byte>();
    public byte[] Tag { get; set; } = Array.Empty<byte>();
    public byte[] EncryptedPayload { get; set; } = Array.Empty<byte>();

    /// <summary>
    /// The raw header bytes (everything before the payload) used as
    /// Associated Data for AES-GCM authentication.
    /// </summary>
    public byte[] AssociatedData { get; set; } = Array.Empty<byte>();
}
