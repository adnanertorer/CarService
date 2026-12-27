using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Domain.Entities;
using Adoroid.CarService.Domain.Enums;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Adoroid.CarService.Infrastructure.Auth;

/// <summary>
/// Issues and checks 6-digit one-time codes. Only a salted SHA-256 hash of the code is stored
/// (format: <c>{saltBase64}${hashBase64}</c>), together with its purpose, expiry and failed-attempt count.
/// The short lifetime and attempt limit are what protect the small code space; endpoint rate limiting adds to that.
/// </summary>
public sealed class OtpService(IOptions<OtpOptions> options, TimeProvider timeProvider) : IOtpService
{
    private const int SaltSize = 16;
    private readonly OtpOptions _options = options.Value;

    public string Issue(User user, OtpPurpose purpose)
    {
        ArgumentNullException.ThrowIfNull(user);

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6", CultureInfo.InvariantCulture);

        user.OtpCodeHash = Hash(code, RandomNumberGenerator.GetBytes(SaltSize));
        user.OtpPurpose = purpose;
        user.OtpExpiresAt = UtcNow().AddMinutes(_options.LifetimeMinutes);
        user.OtpAttemptCount = 0;

        return code;
    }

    public bool CanIssue(User user, OtpPurpose purpose)
    {
        ArgumentNullException.ThrowIfNull(user);

        if (user.OtpCodeHash is null || user.OtpPurpose != purpose || user.OtpExpiresAt is null)
            return true;

        var issuedAt = user.OtpExpiresAt.Value.AddMinutes(-_options.LifetimeMinutes);
        return UtcNow() >= issuedAt.AddSeconds(_options.ResendCooldownSeconds);
    }

    public OtpVerificationResult Verify(User user, OtpPurpose purpose, string code)
    {
        ArgumentNullException.ThrowIfNull(user);

        if (user.OtpCodeHash is null || user.OtpPurpose != purpose || user.OtpExpiresAt is null)
            return OtpVerificationResult.Invalid;

        if (user.OtpAttemptCount >= _options.MaxAttempts)
        {
            Clear(user);
            return OtpVerificationResult.TooManyAttempts;
        }

        if (UtcNow() >= user.OtpExpiresAt.Value)
        {
            Clear(user);
            return OtpVerificationResult.Expired;
        }

        if (!Matches(user.OtpCodeHash, code))
        {
            user.OtpAttemptCount++;

            if (user.OtpAttemptCount >= _options.MaxAttempts)
            {
                Clear(user);
                return OtpVerificationResult.TooManyAttempts;
            }

            return OtpVerificationResult.Invalid;
        }

        Clear(user);
        return OtpVerificationResult.Success;
    }

    private DateTime UtcNow() => timeProvider.GetUtcNow().UtcDateTime;

    private static void Clear(User user)
    {
        user.OtpCodeHash = null;
        user.OtpPurpose = null;
        user.OtpExpiresAt = null;
        user.OtpAttemptCount = 0;
    }

    private static string Hash(string code, byte[] salt)
        => $"{Convert.ToBase64String(salt)}${Convert.ToBase64String(ComputeHash(code, salt))}";

    private static byte[] ComputeHash(string code, byte[] salt)
        => SHA256.HashData([.. salt, .. Encoding.UTF8.GetBytes(code)]);

    private static bool Matches(string storedHash, string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
            return false;

        var parts = storedHash.Split('$');
        if (parts.Length != 2)
            return false;

        byte[] salt;
        byte[] expected;
        try
        {
            salt = Convert.FromBase64String(parts[0]);
            expected = Convert.FromBase64String(parts[1]);
        }
        catch (FormatException)
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(ComputeHash(code.Trim(), salt), expected);
    }
}
