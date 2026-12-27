namespace Adoroid.CarService.Infrastructure.Auth;

public sealed class OtpOptions
{
    public const string SectionName = "Otp";

    public int LifetimeMinutes { get; set; } = 10;
    public int MaxAttempts { get; set; } = 5;
}
