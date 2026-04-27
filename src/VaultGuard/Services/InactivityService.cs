using System.Windows.Threading;
using SentinelVault.Services.Interfaces;

namespace SentinelVault.Services;

/// <summary>
/// Monitors user inactivity via a DispatcherTimer and raises 
/// InactivityTimeout when the configured idle period elapses.
/// Reset() should be called on every meaningful user interaction.
/// </summary>
public sealed class InactivityService : IInactivityService
{
    private DispatcherTimer? _timer;
    private int _timeoutMinutes;

    /// <inheritdoc/>
    public event EventHandler? InactivityTimeout;

    /// <inheritdoc/>
    public void Start(int timeoutMinutes)
    {
        if (timeoutMinutes <= 0) return;

        _timeoutMinutes = timeoutMinutes;
        Stop();

        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMinutes(timeoutMinutes)
        };
        _timer.Tick += OnTimerTick;
        _timer.Start();
    }

    /// <inheritdoc/>
    public void Stop()
    {
        if (_timer != null)
        {
            _timer.Tick -= OnTimerTick;
            _timer.Stop();
            _timer = null;
        }
    }

    /// <inheritdoc/>
    public void Reset()
    {
        if (_timer != null && _timeoutMinutes > 0)
        {
            _timer.Stop();
            _timer.Start();
        }
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        _timer?.Stop();
        InactivityTimeout?.Invoke(this, EventArgs.Empty);
    }
}
