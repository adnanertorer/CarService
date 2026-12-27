using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Domain.Enums;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Adoroid.CarService.Infrastructure.Auth;

/// <summary>
/// Hashes passwords with PBKDF2-HMAC-SHA512 and a random salt per password.
/// Stored format: <c>pbkdf2-sha512${iterations}${saltBase64}${hashBase64}</c>.
/// Values without this prefix are treated as legacy AES ciphertext so existing users can still log in;
/// they are reported as <see cref="PasswordVerificationResult.SuccessRehashNeeded"/> and replaced on their next login.
/// </summary>
public sealed class Pbkdf2PasswordHasher(IAesEncryptionHelper legacyEncryption) : IPasswordHasher
{
    public const string Prefix = "pbkdf2-sha512";

    // OWASP Password Storage Cheat Sheet recommendation for PBKDF2-HMAC-SHA512.
    public const int Iterations = 210_000;

    private const int SaltSize = 16;
    private const int HashSize = 64;
    private static readonly HashAlgorithmName Algorithm = HashAlgorithmName.SHA512;

    public string Hash(string password)
    {
        ArgumentNullException.ThrowIfNull(password);

        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, Algorithm, HashSize);

        return Format(Iterations, salt, hash);
    }

    public PasswordVerificationResult Verify(string storedPassword, string providedPassword)
    {
        if (string.IsNullOrEmpty(storedPassword) || providedPassword is null)
            return PasswordVerificationResult.Failed;

        return storedPassword.StartsWith(Prefix + "$", StringComparison.Ordinal)
            ? VerifyPbkdf2(storedPassword, providedPassword)
            : VerifyLegacy(storedPassword, providedPassword);
    }

    public static string Format(int iterations, byte[] salt, byte[] hash)
        => $"{Prefix}${iterations.ToString(CultureInfo.InvariantCulture)}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";

    private static PasswordVerificationResult VerifyPbkdf2(string storedPassword, string providedPassword)
    {
        var parts = storedPassword.Split('$');
        if (parts.Length != 4 ||
            !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var iterations) ||
            iterations <= 0)
        {
            return PasswordVerificationResult.Failed;
        }

        byte[] salt;
        byte[] expected;
        try
        {
            salt = Convert.FromBase64String(parts[2]);
            expected = Convert.FromBase64String(parts[3]);
        }
        catch (FormatException)
        {
            return PasswordVerificationResult.Failed;
        }

        if (salt.Length == 0 || expected.Length == 0)
            return PasswordVerificationResult.Failed;

        var actual = Rfc2898DeriveBytes.Pbkdf2(providedPassword, salt, iterations, Algorithm, expected.Length);

        if (!CryptographicOperations.FixedTimeEquals(actual, expected))
            return PasswordVerificationResult.Failed;

        return iterations < Iterations
            ? PasswordVerificationResult.SuccessRehashNeeded
            : PasswordVerificationResult.Success;
    }

    private PasswordVerificationResult VerifyLegacy(string storedPassword, string providedPassword)
    {
        var legacyValue = legacyEncryption.Encrypt(providedPassword);

        var matches = CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(legacyValue),
            Encoding.UTF8.GetBytes(storedPassword));

        return matches
            ? PasswordVerificationResult.SuccessRehashNeeded
            : PasswordVerificationResult.Failed;
    }
}
