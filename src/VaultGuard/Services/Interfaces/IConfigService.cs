using SentinelVault.Models;

namespace SentinelVault.Services.Interfaces;

/// <summary>
/// Manages non-sensitive application configuration (config.json).
/// </summary>
public interface IConfigService
{
    /// <summary>Loads configuration from disk, or returns defaults.</summary>
    AppConfig Load();

    /// <summary>Saves configuration to disk.</summary>
    void Save(AppConfig config);
}
