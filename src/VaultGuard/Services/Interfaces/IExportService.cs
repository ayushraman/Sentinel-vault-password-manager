using SentinelVault.Models;

namespace SentinelVault.Services.Interfaces;

/// <summary>
/// Handles encrypted export and import of vault entries.
/// </summary>
public interface IExportService
{
    /// <summary>
    /// Exports entries to an encrypted file.
    /// </summary>
    void ExportEncrypted(string filePath, string password, IReadOnlyList<PasswordEntry> entries);

    /// <summary>
    /// Imports entries from an encrypted export file.
    /// </summary>
    List<PasswordEntry> ImportEncrypted(string filePath, string password);

    /// <summary>
    /// Exports entries as a well-formatted plain-text file grouped by category.
    /// </summary>
    void ExportAsText(string filePath, IReadOnlyList<PasswordEntry> entries);

    /// <summary>
    /// Exports entries as a CSV file with headers.
    /// </summary>
    void ExportAsCsv(string filePath, IReadOnlyList<PasswordEntry> entries);
}
