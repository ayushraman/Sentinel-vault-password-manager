using System.Text.Json.Serialization;

namespace SentinelVault.Models;

/// <summary>
/// The decrypted vault contents. Serialized to JSON before encryption.
/// </summary>
public sealed class VaultData
{
    [JsonPropertyName("version")]
    public int Version { get; set; } = 1;

    [JsonPropertyName("createdUtc")]
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    [JsonPropertyName("lastModifiedUtc")]
    public DateTime LastModifiedUtc { get; set; } = DateTime.UtcNow;

    [JsonPropertyName("entries")]
    public List<PasswordEntry> Entries { get; set; } = new();
}
