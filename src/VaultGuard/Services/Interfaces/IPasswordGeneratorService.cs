namespace SentinelVault.Services.Interfaces;

/// <summary>
/// Password generation with configurable character sets.
/// </summary>
public interface IPasswordGeneratorService
{
    /// <summary>
    /// Generates a random password using cryptographically secure RNG.
    /// </summary>
    string Generate(int length, bool includeUppercase, bool includeLowercase, bool includeNumbers, bool includeSymbols);

    /// <summary>
    /// Estimates password strength on a 0-4 scale.
    /// </summary>
    PasswordStrength EstimateStrength(string password);
}

public enum PasswordStrength
{
    VeryWeak = 0,
    Weak = 1,
    Fair = 2,
    Strong = 3,
    VeryStrong = 4
}
