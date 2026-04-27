using SentinelVault.Models;

namespace SentinelVault.Services.Interfaces;

/// <summary>
/// Manages the vault.recovery sidecar file — sets up and executes both
/// recovery methods (recovery key and security questions).
/// </summary>
public interface IRecoveryService
{
    /// <summary>Whether a vault.recovery file exists.</summary>
    bool RecoveryExists();

    /// <summary>Loads the recovery data from disk.</summary>
    RecoveryData? LoadRecoveryData();

    /// <summary>
    /// Generates a new random recovery key, encrypts vaultKey with it,
    /// stores the result in data, and returns the formatted key string to show the user.
    /// </summary>
    (string FormattedKey, RecoveryData Data) SetupRecoveryKey(byte[] vaultKey, RecoveryData? existing = null);

    /// <summary>
    /// Derives an AES key from the security question answers and uses it to
    /// encrypt vaultKey, storing the result in data.
    /// </summary>
    RecoveryData SetupSecurityQuestions(byte[] vaultKey, List<string> questions, List<string> answers, RecoveryData? existing = null);

    /// <summary>Saves recovery data to the vault.recovery sidecar file.</summary>
    void Save(RecoveryData data);

    /// <summary>Deletes the vault.recovery sidecar file if it exists.</summary>
    void Delete();

    /// <summary>
    /// Decrypts the stored vault key blob using the provided recovery key string.
    /// Returns the raw vault key bytes. Throws if key is invalid.
    /// </summary>
    byte[] DecryptWithRecoveryKey(string formattedKey, RecoveryData data);

    /// <summary>
    /// Derives key from security question answers and decrypts the stored vault key blob.
    /// Returns the raw vault key bytes. Throws CryptographicException if answers are wrong.
    /// </summary>
    byte[] DecryptWithAnswers(List<string> answers, RecoveryData data);
}
