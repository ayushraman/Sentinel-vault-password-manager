using System.Windows;
using System.Windows.Threading;
using SentinelVault.Services.Interfaces;

namespace SentinelVault.Services;

/// <summary>
/// Copies text to the Windows clipboard and automatically clears it after a configurable delay.
/// </summary>
public sealed class ClipboardService : IClipboardService
{
    private DispatcherTimer? _clearTimer;
    private readonly Dispatcher _dispatcher;

    public ClipboardService()
    {
        _dispatcher = Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;
    }

    /// <inheritdoc/>
    public void CopyWithAutoClear(string text, int clearAfterSeconds)
    {
        _dispatcher.Invoke(() =>
        {
            Clipboard.SetText(text);
        });

        // Cancel any existing timer
        _clearTimer?.Stop();

        if (clearAfterSeconds > 0)
        {
            _clearTimer = new DispatcherTimer(DispatcherPriority.Normal, _dispatcher)
            {
                Interval = TimeSpan.FromSeconds(clearAfterSeconds)
            };
            _clearTimer.Tick += (_, _) =>
            {
                ClearClipboard();
                _clearTimer.Stop();
            };
            _clearTimer.Start();
        }
    }

    /// <inheritdoc/>
    public void ClearClipboard()
    {
        _dispatcher.Invoke(() =>
        {
            try { Clipboard.Clear(); }
            catch { /* Clipboard may be locked by another process */ }
        });
    }
}
