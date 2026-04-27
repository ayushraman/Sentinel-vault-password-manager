using System.IO;
using System.Text.Json;
using SentinelVault.Models;
using SentinelVault.Services.Interfaces;

namespace SentinelVault.Services;

/// <summary>
/// Reads and writes the config.json file containing non-sensitive user preferences.
/// </summary>
public sealed class ConfigService : IConfigService
{
    private readonly string _configPath;

    public ConfigService(string configPath)
    {
        _configPath = configPath ?? throw new ArgumentNullException(nameof(configPath));
    }

    /// <inheritdoc/>
    public AppConfig Load()
    {
        try
        {
            if (!File.Exists(_configPath))
                return new AppConfig();

            string json = File.ReadAllText(_configPath);
            return JsonSerializer.Deserialize<AppConfig>(json) ?? new AppConfig();
        }
        catch
        {
            // If config is corrupt, return defaults
            return new AppConfig();
        }
    }

    /// <inheritdoc/>
    public void Save(AppConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        string json = JsonSerializer.Serialize(config, new JsonSerializerOptions
        {
            WriteIndented = true
        });

        string? dir = Path.GetDirectoryName(_configPath);
        if (dir != null && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        // Atomic write
        string tempPath = _configPath + ".tmp";
        File.WriteAllText(tempPath, json);
        File.Move(tempPath, _configPath, overwrite: true);
    }
}
