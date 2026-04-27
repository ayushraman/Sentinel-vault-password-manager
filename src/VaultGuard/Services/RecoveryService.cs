using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using SentinelVault.Models;
using SentinelVault.Services.Interfaces;

namespace SentinelVault.Services;

/// <summary>
/// Implements the vault.recovery sidecar approach:
///   Recovery Key — Random 32-byte recovery key (displayed as SVLT-XXXX-XXXX-XXXX-XXXX)
///   Security Questions — Security questions with PBKDF2-SHA512 answer hashing (300k iterations)
///
/// The sidecar stores the vault's already-derived key (PBKDF2 of master password),
/// itself encrypted with each recovery credential, so no changes are made to vault.dat.
/// </summary>
public sealed class RecoveryService : IRecoveryService
{
    private readonly ICryptoService _crypto;
    private readonly string _recoveryPath;

    private const int AnswersIterations = 300_000;

    public RecoveryService(ICryptoService crypto, string recoveryPath)
    {
        _crypto = crypto ?? throw new ArgumentNullException(nameof(crypto));
        _recoveryPath = recoveryPath ?? throw new ArgumentNullException(nameof(recoveryPath));
    }

    /// <inheritdoc/>
    public bool RecoveryExists() => File.Exists(_recoveryPath);

    /// <inheritdoc/>
    public RecoveryData? LoadRecoveryData()
    {
        if (!File.Exists(_recoveryPath)) return null;
        string json = File.ReadAllText(_recoveryPath, Encoding.UTF8);
        return JsonSerializer.Deserialize<RecoveryData>(json);
    }

    /// <inheritdoc/>
    public (string FormattedKey, RecoveryData Data) SetupRecoveryKey(byte[] vaultKey, RecoveryData? existing = null)
    {
        ArgumentNullException.ThrowIfNull(vaultKey);

        // Generate a 32-byte random key — this IS the AES-256 key
        byte[] recoveryKeyBytes = RandomNumberGenerator.GetBytes(32);
        string formatted = FormatRecoveryKey(recoveryKeyBytes);

        try
        {
            var (ciphertext, nonce, tag) = _crypto.Encrypt(vaultKey, recoveryKeyBytes);

            var data = existing ?? new RecoveryData();
            data.HasRecoveryKey = true;
            data.RecoveryKeyNonce = Convert.ToBase64String(nonce);
            data.RecoveryKeyTag = Convert.ToBase64String(tag);
            data.VaultKeyByRecoveryKey = Convert.ToBase64String(ciphertext);

            return (formatted, data);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(recoveryKeyBytes);
        }
    }

    /// <inheritdoc/>
    public RecoveryData SetupSecurityQuestions(
        byte[] vaultKey,
        List<string> questions,
        List<string> answers,
        RecoveryData? existing = null)
    {
        ArgumentNullException.ThrowIfNull(vaultKey);
        if (questions.Count == 0) throw new ArgumentException("At least one question required.");
        if (questions.Count != answers.Count) throw new ArgumentException("Questions and answers must have same count.");

        string combined = CombineAnswers(answers);
        byte[] salt = _crypto.GenerateSalt(32);
        byte[] answersKey = DeriveAnswersKey(combined, salt);

        try
        {
            var (ciphertext, nonce, tag) = _crypto.Encrypt(vaultKey, answersKey);

            var data = existing ?? new RecoveryData();
            data.HasSecurityQuestions = true;
            data.SecurityQuestions = questions.ToList();
            data.AnswersSalt = Convert.ToBase64String(salt);
            data.AnswersNonce = Convert.ToBase64String(nonce);
            data.AnswersTag = Convert.ToBase64String(tag);
            data.VaultKeyByAnswers = Convert.ToBase64String(ciphertext);

            return data;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(answersKey);
        }
    }

    /// <inheritdoc/>
    public void Save(RecoveryData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        string? dir = Path.GetDirectoryName(_recoveryPath);
        if (dir != null && !Directory.Exists(dir)) Directory.CreateDirectory(dir);

        string json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
        string temp = _recoveryPath + ".tmp";
        File.WriteAllText(temp, json, Encoding.UTF8);
        File.Move(temp, _recoveryPath, overwrite: true);
    }

    /// <inheritdoc/>
    public void Delete()
    {
        if (File.Exists(_recoveryPath))
            File.Delete(_recoveryPath);
    }

    /// <inheritdoc/>
    public byte[] DecryptWithRecoveryKey(string formattedKey, RecoveryData data)
    {
        ArgumentException.ThrowIfNullOrEmpty(formattedKey);
        ArgumentNullException.ThrowIfNull(data);
        if (!data.HasRecoveryKey) throw new InvalidOperationException("Recovery key not set up.");

        byte[] recoveryKeyBytes = ParseRecoveryKey(formattedKey);
        try
        {
            byte[] nonce = Convert.FromBase64String(data.RecoveryKeyNonce!);
            byte[] tag = Convert.FromBase64String(data.RecoveryKeyTag!);
            byte[] ciphertext = Convert.FromBase64String(data.VaultKeyByRecoveryKey!);
            return _crypto.Decrypt(ciphertext, recoveryKeyBytes, nonce, tag);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(recoveryKeyBytes);
        }
    }

    /// <inheritdoc/>
    public byte[] DecryptWithAnswers(List<string> answers, RecoveryData data)
    {
        ArgumentNullException.ThrowIfNull(answers);
        ArgumentNullException.ThrowIfNull(data);
        if (!data.HasSecurityQuestions) throw new InvalidOperationException("Security questions not set up.");

        string combined = CombineAnswers(answers);
        byte[] salt = Convert.FromBase64String(data.AnswersSalt!);
        byte[] answersKey = DeriveAnswersKey(combined, salt);

        try
        {
            byte[] nonce = Convert.FromBase64String(data.AnswersNonce!);
            byte[] tag = Convert.FromBase64String(data.AnswersTag!);
            byte[] ciphertext = Convert.FromBase64String(data.VaultKeyByAnswers!);
            return _crypto.Decrypt(ciphertext, answersKey, nonce, tag);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(answersKey);
        }
    }

    // ── Helpers ──────────────────────────────────────────────────────

    /// <summary>
    /// Formats 32 bytes as SVLT-XXXXXXXXXXXXXXXX-XXXXXXXXXXXXXXXX-XXXXXXXXXXXXXXXX-XXXXXXXXXXXXXXXX
    /// (4 groups of 16 uppercase hex chars = 8 bytes each).
    /// </summary>
    public static string FormatRecoveryKey(byte[] key)
    {
        string hex = Convert.ToHexString(key); // 64 chars
        return $"SVLT-{hex[..16]}-{hex[16..32]}-{hex[32..48]}-{hex[48..64]}";
    }

    /// <summary>Parses a SVLT-formatted recovery key back to 32 bytes.</summary>
    public static byte[] ParseRecoveryKey(string formatted)
    {
        string hex = formatted.Trim().ToUpperInvariant()
            .Replace("SVLT-", "")
            .Replace("-", "")
            .Replace(" ", "");

        if (hex.Length != 64)
            throw new ArgumentException("Invalid recovery key — expected 64 hex characters.");

        return Convert.FromHexString(hex);
    }

    private byte[] DeriveAnswersKey(string combined, byte[] salt)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(combined);
        try
        {
            using var pbkdf2 = new Rfc2898DeriveBytes(bytes, salt, AnswersIterations, HashAlgorithmName.SHA512);
            return pbkdf2.GetBytes(32);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(bytes);
        }
    }

    private static string CombineAnswers(List<string> answers) =>
        string.Join("|", answers.Select(a => a.Trim().ToLowerInvariant()));
}
