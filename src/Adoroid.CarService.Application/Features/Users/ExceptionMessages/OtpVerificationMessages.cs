using Adoroid.CarService.Domain.Enums;

namespace Adoroid.CarService.Application.Features.Users.ExceptionMessages;

public static class OtpVerificationMessages
{
    public static string For(OtpVerificationResult result) => result switch
    {
        OtpVerificationResult.Expired => BusinessExceptionMessages.OtpExpired,
        OtpVerificationResult.TooManyAttempts => BusinessExceptionMessages.OtpTooManyAttempts,
        _ => BusinessExceptionMessages.OtpInvalid
    };
}
