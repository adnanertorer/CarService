namespace Adoroid.CarService.Domain.Enums;

public enum OtpVerificationResult
{
    Success = 0,
    Invalid = 1,
    Expired = 2,
    TooManyAttempts = 3
}
