using System.Text.Json.Serialization;

namespace SentinelVault.Models;

/// <summary>
/// Non-sensitive application configuration stored in config.json.
/// </summary>
public sealed class AppConfig
{
    [JsonPropertyName("autoLockMinutes")]
    public int AutoLockMinutes { get; set; } = 5;

    [JsonPropertyName("clearClipboardSeconds")]
    public int ClearClipboardSeconds { get; set; } = 30;

    [JsonPropertyName("autoHidePasswordSeconds")]
    public int AutoHidePasswordSeconds { get; set; } = 5;

    [JsonPropertyName("theme")]
    public string Theme { get; set; } = "Light";

    [JsonPropertyName("windowWidth")]
    public double WindowWidth { get; set; } = 1050;

    [JsonPropertyName("windowHeight")]
    public double WindowHeight { get; set; } = 650;

    [JsonPropertyName("windowLeft")]
    public double WindowLeft { get; set; } = double.NaN;

    [JsonPropertyName("windowTop")]
    public double WindowTop { get; set; } = double.NaN;

    [JsonPropertyName("generatorLength")]
    public int GeneratorLength { get; set; } = 20;

    [JsonPropertyName("generatorIncludeUppercase")]
    public bool GeneratorIncludeUppercase { get; set; } = true;

    [JsonPropertyName("generatorIncludeLowercase")]
    public bool GeneratorIncludeLowercase { get; set; } = true;

    [JsonPropertyName("generatorIncludeNumbers")]
    public bool GeneratorIncludeNumbers { get; set; } = true;

    [JsonPropertyName("generatorIncludeSymbols")]
    public bool GeneratorIncludeSymbols { get; set; } = true;

    [JsonPropertyName("maxFailedAttempts")]
    public int MaxFailedAttempts { get; set; } = 5;

    [JsonPropertyName("lockoutBaseSeconds")]
    public int LockoutBaseSeconds { get; set; } = 30;

    [JsonPropertyName("lockOnMinimize")]
    public bool LockOnMinimize { get; set; } = true;
}
