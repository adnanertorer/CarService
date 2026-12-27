using Adoroid.CarService.Domain.Entities;
using Adoroid.CarService.Domain.Enums;

namespace Adoroid.CarService.Application.Common.Abstractions.Auth;

public interface IOtpService
{
    /// <summary>
    /// Generates a new one-time code for <paramref name="user"/> and stores only its hash, purpose and expiry,
    /// resetting the attempt counter. Returns the plain code so it can be sent; the caller must save the user.
    /// </summary>
    string Issue(User user, OtpPurpose purpose);

    /// <summary>
    /// False while a code for the same purpose was issued less than the resend cooldown ago,
    /// so repeated requests can't flood the user's inbox.
    /// </summary>
    bool CanIssue(User user, OtpPurpose purpose);

    /// <summary>
    /// Checks <paramref name="code"/> against the user's pending code. Updates the user's OTP state
    /// (failed attempts, clearing on success, expiry or lockout), so the caller must save the user in every case.
    /// </summary>
    OtpVerificationResult Verify(User user, OtpPurpose purpose, string code);
}
