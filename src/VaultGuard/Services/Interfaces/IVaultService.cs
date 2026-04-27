using SentinelVault.Models;

namespace SentinelVault.Services.Interfaces;

/// <summary>
/// Manages vault lifecycle: creation, unlock, save, lock, CRUD operations.
/// </summary>
public interface IVaultService
{
    /// <summary>Whether a vault file exists on disk.</summary>
    bool VaultExists();

    /// <summary>Whether the vault is currently unlocked in memory.</summary>
    bool IsUnlocked { get; }

    /// <summary>Creates a new vault with the given master password.</summary>
    VaultData CreateVault(string masterPassword);

    /// <summary>Unlocks an existing vault with the master password.</summary>
    VaultData UnlockVault(string masterPassword);

    /// <summary>Saves the current in-memory vault to disk (re-encrypts).</summary>
    void SaveVault();

    /// <summary>Locks the vault, wiping all sensitive data from memory.</summary>
    void LockVault();

    /// <summary>Adds a new entry to the vault.</summary>
    void AddEntry(PasswordEntry entry);

    /// <summary>Updates an existing entry.</summary>
    void UpdateEntry(PasswordEntry entry);

    /// <summary>Deletes an entry by ID.</summary>
    void DeleteEntry(Guid id);

    /// <summary>Gets all entries (vault must be unlocked).</summary>
    IReadOnlyList<PasswordEntry> GetEntries();

    /// <summary>Searches entries by title, username, URL, or category.</summary>
    IReadOnlyList<PasswordEntry> SearchEntries(string query);

    /// <summary>Gets distinct categories from all entries.</summary>
    IReadOnlyList<string> GetCategories();

    /// <summary>Changes the master password (re-encrypts vault with new key).</summary>
    void ChangeMasterPassword(string currentPassword, string newPassword);

    /// <summary>
    /// Returns a copy of the vault's current derived key and KDF parameters.
    /// Vault must be unlocked. Caller is responsible for zeroing the returned key.
    /// </summary>
    (byte[] Key, byte[] Salt, int Iterations) GetVaultKeyMaterial();

    /// <summary>
    /// Re-creates the vault using a previously recovered vault key, then re-encrypts
    /// with the supplied new master password. Leaves the vault unlocked on success.
    /// </summary>
    VaultData RecoverVault(byte[] recoveredVaultKey, string newMasterPassword);
}
