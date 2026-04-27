using System.Text.Json.Serialization;

namespace SentinelVault.Models;

/// <summary>
/// Represents a single credential entry in the vault.
/// </summary>
public sealed class PasswordEntry
{
    [JsonPropertyName("id")]
    public Guid Id { get; set; } = Guid.NewGuid();

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("username")]
    public string Username { get; set; } = string.Empty;

    [JsonPropertyName("password")]
    public string Password { get; set; } = string.Empty;

    [JsonPropertyName("url")]
    public string? Url { get; set; }

    [JsonPropertyName("notes")]
    public string? Notes { get; set; }

    [JsonPropertyName("category")]
    public string Category { get; set; } = "General";

    [JsonPropertyName("isFavorite")]
    public bool IsFavorite { get; set; }

    [JsonPropertyName("createdUtc")]
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    [JsonPropertyName("modifiedUtc")]
    public DateTime ModifiedUtc { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Creates a deep clone of this entry.
    /// </summary>
    public PasswordEntry Clone() => new()
    {
        Id = Id,
        Title = Title,
        Username = Username,
        Password = Password,
        Url = Url,
        Notes = Notes,
        Category = Category,
        IsFavorite = IsFavorite,
        CreatedUtc = CreatedUtc,
        ModifiedUtc = ModifiedUtc
    };
}
