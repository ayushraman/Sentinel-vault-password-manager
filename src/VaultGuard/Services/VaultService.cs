using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using SentinelVault.Models;
using SentinelVault.Services.Interfaces;

namespace SentinelVault.Services;

/// <summary>
/// Manages the vault file lifecycle: create, unlock, save, lock, and CRUD operations.
/// Holds the derived encryption key in memory (protected via DPAPI) while unlocked.
/// </summary>
public sealed class VaultService : IVaultService, IDisposable
{
    private readonly ICryptoService _crypto;
    private readonly string _vaultPath;

    // In-memory state (only populated while unlocked)
    private VaultData? _vaultData;
    private byte[]? _derivedKey;
    private byte[]? _salt;
    private int _iterations;

    public VaultService(ICryptoService crypto, string vaultPath)
    {
        _crypto = crypto ?? throw new ArgumentNullException(nameof(crypto));
        _vaultPath = vaultPath ?? throw new ArgumentNullException(nameof(vaultPath));
    }

    /// <inheritdoc/>
    public bool VaultExists() => File.Exists(_vaultPath);

    /// <inheritdoc/>
    public bool IsUnlocked => _vaultData != null && _derivedKey != null;

    /// <inheritdoc/>
    public VaultData CreateVault(string masterPassword)
    {
        var (valid, error) = _crypto.ValidateMasterPassword(masterPassword);
        if (!valid)
            throw new ArgumentException(error);

        if (VaultExists())
            throw new InvalidOperationException("A vault already exists. Delete it first or use a different path.");

        _salt = _crypto.GenerateSalt(VaultFileFormat.SaltLength);
        _iterations = VaultFileFormat.DefaultIterations;
        _derivedKey = _crypto.DeriveKey(masterPassword, _salt, _iterations);

        _vaultData = new VaultData
        {
            Version = 1,
            CreatedUtc = DateTime.UtcNow,
            LastModifiedUtc = DateTime.UtcNow,
            Entries = new List<PasswordEntry>()
        };

        SaveVaultInternal();
        return _vaultData;
    }

    /// <inheritdoc/>
    public VaultData UnlockVault(string masterPassword)
    {
        if (!VaultExists())
            throw new FileNotFoundException("Vault file not found.", _vaultPath);

        byte[] fileBytes = File.ReadAllBytes(_vaultPath);
        var header = ParseVaultFile(fileBytes);

        _salt = header.Salt;
        _iterations = header.Iterations;

        byte[] key = _crypto.DeriveKey(masterPassword, header.Salt, header.Iterations);
        try
        {
            byte[] jsonBytes = _crypto.Decrypt(
                header.EncryptedPayload,
                key,
                header.Nonce,
                header.Tag,
                header.AssociatedData);

            string json = Encoding.UTF8.GetString(jsonBytes);
            CryptographicOperations.ZeroMemory(jsonBytes);

            _vaultData = JsonSerializer.Deserialize<VaultData>(json)
                         ?? throw new InvalidDataException("Failed to deserialize vault data.");

            // Store key for future saves
            _derivedKey = key;
            return _vaultData;
        }
        catch (CryptographicException)
        {
            CryptographicOperations.ZeroMemory(key);
            throw new UnauthorizedAccessException("Invalid master password.");
        }
    }

    /// <inheritdoc/>
    public void SaveVault()
    {
        EnsureUnlocked();
        _vaultData!.LastModifiedUtc = DateTime.UtcNow;
        SaveVaultInternal();
    }

    /// <inheritdoc/>
    public void LockVault()
    {
        if (_derivedKey != null)
        {
            CryptographicOperations.ZeroMemory(_derivedKey);
            _derivedKey = null;
        }

        // Clear sensitive entry data
        if (_vaultData?.Entries != null)
        {
            foreach (var entry in _vaultData.Entries)
            {
                entry.Password = string.Empty;
                entry.Notes = string.Empty;
            }
        }

        _vaultData = null;
        _salt = null;
        _iterations = 0;

        // Hint GC to collect sensitive objects
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, true, true);
    }

    /// <inheritdoc/>
    public void AddEntry(PasswordEntry entry)
    {
        EnsureUnlocked();
        ArgumentNullException.ThrowIfNull(entry);

        entry.Id = Guid.NewGuid();
        entry.CreatedUtc = DateTime.UtcNow;
        entry.ModifiedUtc = DateTime.UtcNow;

        _vaultData!.Entries.Add(entry);
        SaveVault();
    }

    /// <inheritdoc/>
    public void UpdateEntry(PasswordEntry entry)
    {
        EnsureUnlocked();
        ArgumentNullException.ThrowIfNull(entry);

        var existing = _vaultData!.Entries.FirstOrDefault(e => e.Id == entry.Id)
                       ?? throw new KeyNotFoundException($"Entry {entry.Id} not found.");

        existing.Title = entry.Title;
        existing.Username = entry.Username;
        existing.Password = entry.Password;
        existing.Url = entry.Url;
        existing.Notes = entry.Notes;
        existing.Category = entry.Category;
        existing.IsFavorite = entry.IsFavorite;
        existing.ModifiedUtc = DateTime.UtcNow;

        SaveVault();
    }

    /// <inheritdoc/>
    public void DeleteEntry(Guid id)
    {
        EnsureUnlocked();
        int removed = _vaultData!.Entries.RemoveAll(e => e.Id == id);
        if (removed == 0)
            throw new KeyNotFoundException($"Entry {id} not found.");
        SaveVault();
    }

    /// <inheritdoc/>
    public IReadOnlyList<PasswordEntry> GetEntries()
    {
        EnsureUnlocked();
        return _vaultData!.Entries.AsReadOnly();
    }

    /// <inheritdoc/>
    public IReadOnlyList<PasswordEntry> SearchEntries(string query)
    {
        EnsureUnlocked();
        if (string.IsNullOrWhiteSpace(query))
            return _vaultData!.Entries.AsReadOnly();

        string q = query.Trim().ToLowerInvariant();
        return _vaultData!.Entries
            .Where(e =>
                e.Title.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                e.Username.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                (e.Url?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false) ||
                e.Category.Contains(q, StringComparison.OrdinalIgnoreCase))
            .ToList()
            .AsReadOnly();
    }

    /// <inheritdoc/>
    public IReadOnlyList<string> GetCategories()
    {
        EnsureUnlocked();
        return _vaultData!.Entries
            .Select(e => e.Category)
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(c => c)
            .ToList()
            .AsReadOnly();
    }

    /// <inheritdoc/>
    public void ChangeMasterPassword(string currentPassword, string newPassword)
    {
        EnsureUnlocked();

        // Verify current password by attempting to derive the same key
        byte[] currentKey = _crypto.DeriveKey(currentPassword, _salt!, _iterations);
        try
        {
            if (!CryptographicOperations.FixedTimeEquals(currentKey, _derivedKey))
                throw new UnauthorizedAccessException("Current password is incorrect.");
        }
        finally
        {
            CryptographicOperations.ZeroMemory(currentKey);
        }

        var (valid, error) = _crypto.ValidateMasterPassword(newPassword);
        if (!valid) throw new ArgumentException(error);

        // Generate new salt and derive new key
        CryptographicOperations.ZeroMemory(_derivedKey!);
        _salt = _crypto.GenerateSalt(VaultFileFormat.SaltLength);
        _derivedKey = _crypto.DeriveKey(newPassword, _salt, _iterations);

        SaveVaultInternal();
    }

    /// <inheritdoc/>
    public (byte[] Key, byte[] Salt, int Iterations) GetVaultKeyMaterial()
    {
        EnsureUnlocked();
        byte[] keyCopy = new byte[_derivedKey!.Length];
        _derivedKey.CopyTo(keyCopy, 0);
        byte[] saltCopy = new byte[_salt!.Length];
        _salt.CopyTo(saltCopy, 0);
        return (keyCopy, saltCopy, _iterations);
    }

    /// <inheritdoc/>
    public VaultData RecoverVault(byte[] recoveredVaultKey, string newMasterPassword)
    {
        ArgumentNullException.ThrowIfNull(recoveredVaultKey);
        var (valid, error) = _crypto.ValidateMasterPassword(newMasterPassword);
        if (!valid) throw new ArgumentException(error);

        if (!File.Exists(_vaultPath))
            throw new FileNotFoundException("Vault file not found.", _vaultPath);

        // Decrypt vault with the recovered key
        byte[] fileBytes = File.ReadAllBytes(_vaultPath);
        var header = ParseVaultFile(fileBytes);

        byte[] jsonBytes = _crypto.Decrypt(
            header.EncryptedPayload, recoveredVaultKey, header.Nonce, header.Tag, header.AssociatedData);

        string json = Encoding.UTF8.GetString(jsonBytes);
        CryptographicOperations.ZeroMemory(jsonBytes);

        _vaultData = JsonSerializer.Deserialize<VaultData>(json)
                     ?? throw new InvalidDataException("Failed to deserialize vault.");

        // Re-encrypt with new master password and fresh salt
        if (_derivedKey != null) CryptographicOperations.ZeroMemory(_derivedKey);
        _salt = _crypto.GenerateSalt(VaultFileFormat.SaltLength);
        _iterations = VaultFileFormat.DefaultIterations;
        _derivedKey = _crypto.DeriveKey(newMasterPassword, _salt, _iterations);

        SaveVaultInternal();
        return _vaultData;
    }

    public void Dispose()
    {
        LockVault();
    }

    // ── Private helpers ──────────────────────────────────────────────

    private void EnsureUnlocked()
    {
        if (!IsUnlocked)
            throw new InvalidOperationException("Vault is locked.");
    }

    private void SaveVaultInternal()
    {
        string json = JsonSerializer.Serialize(_vaultData, new JsonSerializerOptions
        {
            WriteIndented = false
        });
        byte[] jsonBytes = Encoding.UTF8.GetBytes(json);

        try
        {
            // Build the header (associated data) first
            byte[] headerBytes = BuildHeaderBytes();

            // Encrypt with associated data
            var (ciphertext, nonce, tag) = _crypto.Encrypt(jsonBytes, _derivedKey!, headerBytes);

            // Write complete file
            byte[] fileBytes = BuildVaultFile(headerBytes, nonce, tag, ciphertext);

            // Atomic write: write to temp file then rename
            string tempPath = _vaultPath + ".tmp";
            File.WriteAllBytes(tempPath, fileBytes);
            File.Move(tempPath, _vaultPath, overwrite: true);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(jsonBytes);
        }
    }

    private byte[] BuildHeaderBytes()
    {
        using var ms = new MemoryStream();
        using var writer = new BinaryWriter(ms);

        writer.Write(VaultFileFormat.MagicBytes);
        writer.Write(VaultFileFormat.CurrentVersion);
        writer.Write(VaultFileFormat.KdfPbkdf2Sha512);
        writer.Write(VaultFileFormat.EncAes256Gcm);
        writer.Write(_iterations);
        writer.Write((ushort)_salt!.Length);
        writer.Write(_salt);

        writer.Flush();
        return ms.ToArray();
    }

    private static byte[] BuildVaultFile(byte[] header, byte[] nonce, byte[] tag, byte[] ciphertext)
    {
        using var ms = new MemoryStream();
        using var writer = new BinaryWriter(ms);

        // Header (associated data)
        writer.Write(header);

        // Nonce
        writer.Write((ushort)nonce.Length);
        writer.Write(nonce);

        // Tag
        writer.Write((ushort)tag.Length);
        writer.Write(tag);

        // Payload
        writer.Write(ciphertext.Length);
        writer.Write(ciphertext);

        writer.Flush();
        return ms.ToArray();
    }

    private static VaultFileHeader ParseVaultFile(byte[] fileBytes)
    {
        using var ms = new MemoryStream(fileBytes);
        using var reader = new BinaryReader(ms);

        // Magic bytes
        byte[] magic = reader.ReadBytes(4);
        if (!magic.SequenceEqual(VaultFileFormat.MagicBytes))
            throw new InvalidDataException("Not a valid SentinelVault file (bad magic bytes).");

        var header = new VaultFileHeader
        {
            Version = reader.ReadUInt16()
        };

        if (header.Version != VaultFileFormat.CurrentVersion)
            throw new InvalidDataException($"Unsupported vault version: {header.Version}");

        header.KdfAlgorithm = reader.ReadByte();
        header.EncAlgorithm = reader.ReadByte();
        header.Iterations = reader.ReadInt32();

        ushort saltLen = reader.ReadUInt16();
        header.Salt = reader.ReadBytes(saltLen);

        // Associated data = everything from start to here (before nonce)
        long adEnd = ms.Position;
        header.AssociatedData = new byte[adEnd];
        Array.Copy(fileBytes, header.AssociatedData, adEnd);

        // Nonce
        ushort nonceLen = reader.ReadUInt16();
        header.Nonce = reader.ReadBytes(nonceLen);

        // Tag
        ushort tagLen = reader.ReadUInt16();
        header.Tag = reader.ReadBytes(tagLen);

        // Payload
        int payloadLen = reader.ReadInt32();
        header.EncryptedPayload = reader.ReadBytes(payloadLen);

        return header;
    }
}
