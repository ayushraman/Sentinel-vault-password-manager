using System.Text.Json.Serialization;

namespace SentinelVault.Models;

/// <summary>
/// Persisted as vault.recovery — stores the vault's derived key encrypted
/// via one or both recovery methods, allowing vault access without the master password.
/// </summary>
public sealed class RecoveryData
{
    // ── Recovery Key ───────────────────────────────────────────────────
    [JsonPropertyName("hasRecoveryKey")]
    public bool HasRecoveryKey { get; set; }

    /// <summary>AES-GCM nonce used when encrypting vaultKey with the recovery key.</summary>
    [JsonPropertyName("recoveryKeyNonce")]
    public string? RecoveryKeyNonce { get; set; }

    /// <summary>AES-GCM tag for integrity verification.</summary>
    [JsonPropertyName("recoveryKeyTag")]
    public string? RecoveryKeyTag { get; set; }

    /// <summary>The vault's derived key, AES-GCM encrypted with the recovery key bytes.</summary>
    [JsonPropertyName("vaultKeyByRecoveryKey")]
    public string? VaultKeyByRecoveryKey { get; set; }

    // ── Security Questions ─────────────────────────────────────────────
    [JsonPropertyName("hasSecurityQuestions")]
    public bool HasSecurityQuestions { get; set; }

    [JsonPropertyName("securityQuestions")]
    public List<string> SecurityQuestions { get; set; } = new();

    /// <summary>PBKDF2 salt for deriving the AES key from combined answers.</summary>
    [JsonPropertyName("answersSalt")]
    public string? AnswersSalt { get; set; }

    [JsonPropertyName("answersNonce")]
    public string? AnswersNonce { get; set; }

    [JsonPropertyName("answersTag")]
    public string? AnswersTag { get; set; }

    /// <summary>The vault's derived key, AES-GCM encrypted with PBKDF2(answers).</summary>
    [JsonPropertyName("vaultKeyByAnswers")]
    public string? VaultKeyByAnswers { get; set; }

    [JsonPropertyName("createdUtc")]
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}
