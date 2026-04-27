namespace SentinelVault.Services.Interfaces;

/// <summary>
/// Clipboard operations with auto-clear capability.
/// </summary>
public interface IClipboardService
{
    /// <summary>
    /// Copies text to clipboard and automatically clears it after the specified delay.
    /// </summary>
    void CopyWithAutoClear(string text, int clearAfterSeconds);

    /// <summary>
    /// Immediately clears the clipboard.
    /// </summary>
    void ClearClipboard();
}
