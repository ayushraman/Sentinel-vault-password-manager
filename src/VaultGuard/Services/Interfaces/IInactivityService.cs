namespace SentinelVault.Services.Interfaces;

/// <summary>
/// Tracks user inactivity and raises a timeout event for auto-lock.
/// </summary>
public interface IInactivityService
{
    /// <summary>Starts tracking inactivity with the given timeout.</summary>
    void Start(int timeoutMinutes);

    /// <summary>Stops tracking inactivity.</summary>
    void Stop();

    /// <summary>Resets the inactivity timer (called on user input).</summary>
    void Reset();

    /// <summary>Raised when the inactivity timeout has elapsed.</summary>
    event EventHandler? InactivityTimeout;
}
