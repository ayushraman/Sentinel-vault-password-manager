using System.Security.Cryptography;
using SentinelVault.Services.Interfaces;

namespace SentinelVault.Services;

/// <summary>
/// Generates cryptographically secure random passwords with configurable character sets.
/// </summary>
public sealed class PasswordGeneratorService : IPasswordGeneratorService
{
    private const string Uppercase = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
    private const string Lowercase = "abcdefghijklmnopqrstuvwxyz";
    private const string Numbers = "0123456789";
    private const string Symbols = "!@#$%^&*()-_=+[]{}|;:',.<>?/`~";

    /// <inheritdoc/>
    public string Generate(int length, bool includeUppercase, bool includeLowercase, bool includeNumbers, bool includeSymbols)
    {
        if (length < 4) throw new ArgumentOutOfRangeException(nameof(length), "Minimum password length is 4.");
        if (!includeUppercase && !includeLowercase && !includeNumbers && !includeSymbols)
            throw new ArgumentException("At least one character set must be selected.");

        // Build character pool
        string pool = "";
        var requiredSets = new List<string>();

        if (includeUppercase) { pool += Uppercase; requiredSets.Add(Uppercase); }
        if (includeLowercase) { pool += Lowercase; requiredSets.Add(Lowercase); }
        if (includeNumbers) { pool += Numbers; requiredSets.Add(Numbers); }
        if (includeSymbols) { pool += Symbols; requiredSets.Add(Symbols); }

        char[] password;
        do
        {
            password = new char[length];
            for (int i = 0; i < length; i++)
            {
                password[i] = pool[RandomNumberGenerator.GetInt32(pool.Length)];
            }
        }
        // Ensure at least one char from each required set
        while (!requiredSets.All(set => password.Any(c => set.Contains(c))));

        return new string(password);
    }

    /// <inheritdoc/>
    public PasswordStrength EstimateStrength(string password)
    {
        if (string.IsNullOrEmpty(password))
            return PasswordStrength.VeryWeak;

        int length = password.Length;
        int charsetSize = 0;

        bool hasLower = false, hasUpper = false, hasDigit = false, hasSpecial = false;
        foreach (char c in password)
        {
            if (char.IsLower(c)) hasLower = true;
            else if (char.IsUpper(c)) hasUpper = true;
            else if (char.IsDigit(c)) hasDigit = true;
            else hasSpecial = true;
        }

        if (hasLower) charsetSize += 26;
        if (hasUpper) charsetSize += 26;
        if (hasDigit) charsetSize += 10;
        if (hasSpecial) charsetSize += 30;

        // Calculate entropy: log2(charset^length) = length * log2(charset)
        double entropy = length * Math.Log2(Math.Max(charsetSize, 1));

        return entropy switch
        {
            < 28 => PasswordStrength.VeryWeak,
            < 36 => PasswordStrength.Weak,
            < 60 => PasswordStrength.Fair,
            < 80 => PasswordStrength.Strong,
            _ => PasswordStrength.VeryStrong
        };
    }
}
