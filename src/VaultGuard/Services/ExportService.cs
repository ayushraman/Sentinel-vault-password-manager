using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using SentinelVault.Models;
using SentinelVault.Services.Interfaces;

namespace SentinelVault.Services;

/// <summary>
/// Handles encrypted export/import of vault entries using the same AES-256-GCM format.
/// Export files use the same binary layout as vault.dat but with an independent password.
/// </summary>
public sealed class ExportService : IExportService
{
    private readonly ICryptoService _crypto;

    public ExportService(ICryptoService crypto)
    {
        _crypto = crypto ?? throw new ArgumentNullException(nameof(crypto));
    }

    /// <inheritdoc/>
    public void ExportEncrypted(string filePath, string password, IReadOnlyList<PasswordEntry> entries)
    {
        ArgumentException.ThrowIfNullOrEmpty(filePath);
        ArgumentException.ThrowIfNullOrEmpty(password);
        ArgumentNullException.ThrowIfNull(entries);

        // Wrap entries in a container for serialization
        var exportData = new VaultData
        {
            Version = 1,
            CreatedUtc = DateTime.UtcNow,
            LastModifiedUtc = DateTime.UtcNow,
            Entries = entries.ToList()
        };

        string json = JsonSerializer.Serialize(exportData, new JsonSerializerOptions { WriteIndented = false });
        byte[] jsonBytes = Encoding.UTF8.GetBytes(json);

        try
        {
            byte[] salt = _crypto.GenerateSalt(VaultFileFormat.SaltLength);
            byte[] key = _crypto.DeriveKey(password, salt, VaultFileFormat.DefaultIterations);

            try
            {
                // Build associated data (header)
                byte[] header = BuildExportHeader(salt);
                var (ciphertext, nonce, tag) = _crypto.Encrypt(jsonBytes, key, header);

                byte[] fileBytes = BuildExportFile(header, nonce, tag, ciphertext);

                string? dir = Path.GetDirectoryName(filePath);
                if (dir != null && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                string tempPath = filePath + ".tmp";
                File.WriteAllBytes(tempPath, fileBytes);
                File.Move(tempPath, filePath, overwrite: true);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(key);
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(jsonBytes);
        }
    }

    /// <inheritdoc/>
    public List<PasswordEntry> ImportEncrypted(string filePath, string password)
    {
        ArgumentException.ThrowIfNullOrEmpty(filePath);
        ArgumentException.ThrowIfNullOrEmpty(password);

        if (!File.Exists(filePath))
            throw new FileNotFoundException("Export file not found.", filePath);

        byte[] fileBytes = File.ReadAllBytes(filePath);
        using var ms = new MemoryStream(fileBytes);
        using var reader = new BinaryReader(ms);

        // Parse header (same format as vault)
        byte[] magic = reader.ReadBytes(4);
        if (!magic.SequenceEqual(VaultFileFormat.MagicBytes))
            throw new InvalidDataException("Not a valid SentinelVault export file.");

        ushort version = reader.ReadUInt16();
        byte kdf = reader.ReadByte();
        byte enc = reader.ReadByte();
        int iterations = reader.ReadInt32();
        ushort saltLen = reader.ReadUInt16();
        byte[] salt = reader.ReadBytes(saltLen);

        long adEnd = ms.Position;
        byte[] associatedData = new byte[adEnd];
        Array.Copy(fileBytes, associatedData, adEnd);

        ushort nonceLen = reader.ReadUInt16();
        byte[] nonce = reader.ReadBytes(nonceLen);
        ushort tagLen = reader.ReadUInt16();
        byte[] tag = reader.ReadBytes(tagLen);
        int payloadLen = reader.ReadInt32();
        byte[] ciphertext = reader.ReadBytes(payloadLen);

        byte[] key = _crypto.DeriveKey(password, salt, iterations);
        try
        {
            byte[] jsonBytes = _crypto.Decrypt(ciphertext, key, nonce, tag, associatedData);
            try
            {
                string json = Encoding.UTF8.GetString(jsonBytes);
                var vault = JsonSerializer.Deserialize<VaultData>(json)
                            ?? throw new InvalidDataException("Failed to deserialize export data.");

                // Assign new IDs to imported entries to avoid collisions
                foreach (var entry in vault.Entries)
                {
                    entry.Id = Guid.NewGuid();
                    entry.ModifiedUtc = DateTime.UtcNow;
                }

                return vault.Entries;
            }
            finally
            {
                CryptographicOperations.ZeroMemory(jsonBytes);
            }
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            throw new UnauthorizedAccessException("Invalid export password.");
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }

    private static byte[] BuildExportHeader(byte[] salt)
    {
        using var ms = new MemoryStream();
        using var writer = new BinaryWriter(ms);

        writer.Write(VaultFileFormat.MagicBytes);
        writer.Write(VaultFileFormat.CurrentVersion);
        writer.Write(VaultFileFormat.KdfPbkdf2Sha512);
        writer.Write(VaultFileFormat.EncAes256Gcm);
        writer.Write(VaultFileFormat.DefaultIterations);
        writer.Write((ushort)salt.Length);
        writer.Write(salt);

        writer.Flush();
        return ms.ToArray();
    }

    private static byte[] BuildExportFile(byte[] header, byte[] nonce, byte[] tag, byte[] ciphertext)
    {
        using var ms = new MemoryStream();
        using var writer = new BinaryWriter(ms);

        writer.Write(header);
        writer.Write((ushort)nonce.Length);
        writer.Write(nonce);
        writer.Write((ushort)tag.Length);
        writer.Write(tag);
        writer.Write(ciphertext.Length);
        writer.Write(ciphertext);

        writer.Flush();
        return ms.ToArray();
    }

    /// <inheritdoc/>
    public void ExportAsText(string filePath, IReadOnlyList<PasswordEntry> entries)
    {
        ArgumentException.ThrowIfNullOrEmpty(filePath);
        ArgumentNullException.ThrowIfNull(entries);

        var sb = new StringBuilder();
        sb.AppendLine("╔══════════════════════════════════════════════════════════════╗");
        sb.AppendLine("║              SentinelVault — Password Export (TXT)             ║");
        sb.AppendLine($"║  Exported: {DateTime.Now:yyyy-MM-dd HH:mm:ss}".PadRight(63) + "║");
        sb.AppendLine($"║  Total Entries: {entries.Count}".PadRight(63) + "║");
        sb.AppendLine("╚══════════════════════════════════════════════════════════════╝");
        sb.AppendLine();
        sb.AppendLine("⚠  WARNING: This file contains PLAINTEXT passwords.");
        sb.AppendLine("   Store securely and delete after use.");
        sb.AppendLine();

        // Group by category
        var grouped = entries
            .OrderBy(e => e.Category, StringComparer.OrdinalIgnoreCase)
            .ThenByDescending(e => e.IsFavorite)
            .ThenBy(e => e.Title, StringComparer.OrdinalIgnoreCase)
            .GroupBy(e => e.Category);

        foreach (var group in grouped)
        {
            sb.AppendLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
            sb.AppendLine($"  📁  Category: {group.Key}  ({group.Count()} entries)");
            sb.AppendLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
            sb.AppendLine();

            int idx = 1;
            foreach (var entry in group)
            {
                string fav = entry.IsFavorite ? " ★" : "";
                sb.AppendLine($"  [{idx}] {entry.Title}{fav}");
                sb.AppendLine($"      Username : {entry.Username}");
                sb.AppendLine($"      Password : {entry.Password}");
                if (!string.IsNullOrWhiteSpace(entry.Url))
                    sb.AppendLine($"      URL      : {entry.Url}");
                if (!string.IsNullOrWhiteSpace(entry.Notes))
                    sb.AppendLine($"      Notes    : {entry.Notes}");
                sb.AppendLine($"      Created  : {entry.CreatedUtc:yyyy-MM-dd HH:mm:ss} UTC");
                sb.AppendLine($"      Modified : {entry.ModifiedUtc:yyyy-MM-dd HH:mm:ss} UTC");
                sb.AppendLine();
                idx++;
            }
        }

        sb.AppendLine("═══════════════════════════════════════════════════════════════");
        sb.AppendLine("  End of export. Keep this file safe.");
        sb.AppendLine("═══════════════════════════════════════════════════════════════");

        string? dir = Path.GetDirectoryName(filePath);
        if (dir != null && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
    }

    /// <inheritdoc/>
    public void ExportAsCsv(string filePath, IReadOnlyList<PasswordEntry> entries)
    {
        ArgumentException.ThrowIfNullOrEmpty(filePath);
        ArgumentNullException.ThrowIfNull(entries);

        var sb = new StringBuilder();
        // CSV header
        sb.AppendLine("Category,Favorite,Title,Username,Password,URL,Notes,Created (UTC),Modified (UTC)");

        // Sort by category then title
        var sorted = entries
            .OrderBy(e => e.Category, StringComparer.OrdinalIgnoreCase)
            .ThenByDescending(e => e.IsFavorite)
            .ThenBy(e => e.Title, StringComparer.OrdinalIgnoreCase);

        foreach (var entry in sorted)
        {
            sb.AppendLine(string.Join(",",
                CsvEscape(entry.Category),
                entry.IsFavorite ? "Yes" : "No",
                CsvEscape(entry.Title),
                CsvEscape(entry.Username),
                CsvEscape(entry.Password),
                CsvEscape(entry.Url ?? ""),
                CsvEscape(entry.Notes ?? ""),
                entry.CreatedUtc.ToString("yyyy-MM-dd HH:mm:ss"),
                entry.ModifiedUtc.ToString("yyyy-MM-dd HH:mm:ss")));
        }

        string? dir = Path.GetDirectoryName(filePath);
        if (dir != null && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
    }

    /// <summary>
    /// RFC 4180 CSV field escaping: wrap in quotes if the value contains commas, quotes, or newlines.
    /// </summary>
    private static string CsvEscape(string value)
    {
        if (value.Contains('"') || value.Contains(',') || value.Contains('\n') || value.Contains('\r'))
            return $"\"{value.Replace("\"", "\"\"")}\""; // double-up internal quotes
        return value;
    }
}
