using Adoroid.CarService.Domain.Entities;
using Adoroid.CarService.Domain.Enums;
using Adoroid.CarService.Infrastructure.Auth;
using Microsoft.Extensions.Options;

namespace Adoroid.CarService.Application.Tests.AuthTests;

public class OtpServiceTests
{
    private sealed class ManualTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private readonly ManualTimeProvider _time = new(new DateTimeOffset(2026, 12, 27, 9, 0, 0, TimeSpan.Zero));
    private readonly OtpOptions _options = new() { LifetimeMinutes = 10, MaxAttempts = 5 };

    private OtpService CreateSut() => new(Options.Create(_options), _time);

    private static string WrongCode(string code) => code == "000000" ? "111111" : "000000";

    [Fact]
    public void Issue_ReturnsSixDigitCode_AndStoresOnlyItsHash()
    {
        var user = new User();

        var code = CreateSut().Issue(user, OtpPurpose.PasswordReset);

        Assert.Matches(@"^\d{6}$", code);
        Assert.NotNull(user.OtpCodeHash);
        Assert.NotEqual(code, user.OtpCodeHash);
        Assert.Equal(OtpPurpose.PasswordReset, user.OtpPurpose);
        Assert.Equal((DateTime?)_time.Now.UtcDateTime.AddMinutes(10), user.OtpExpiresAt);
        Assert.Equal(0, user.OtpAttemptCount);
    }

    [Fact]
    public void Verify_Succeeds_OnceAndClearsTheCode()
    {
        var sut = CreateSut();
        var user = new User();
        var code = sut.Issue(user, OtpPurpose.PasswordReset);

        Assert.Equal(OtpVerificationResult.Success, sut.Verify(user, OtpPurpose.PasswordReset, code));
        Assert.Null(user.OtpCodeHash);
        Assert.Equal(OtpVerificationResult.Invalid, sut.Verify(user, OtpPurpose.PasswordReset, code));
    }

    [Fact]
    public void Verify_RejectsCodeIssuedForAnotherPurpose()
    {
        var sut = CreateSut();
        var user = new User();
        var code = sut.Issue(user, OtpPurpose.EmailVerification);

        Assert.Equal(OtpVerificationResult.Invalid, sut.Verify(user, OtpPurpose.PasswordReset, code));
        Assert.NotNull(user.OtpCodeHash);
    }

    [Fact]
    public void Verify_CountsFailedAttempts()
    {
        var sut = CreateSut();
        var user = new User();
        var code = sut.Issue(user, OtpPurpose.PasswordReset);

        Assert.Equal(OtpVerificationResult.Invalid, sut.Verify(user, OtpPurpose.PasswordReset, WrongCode(code)));
        Assert.Equal(1, user.OtpAttemptCount);
        Assert.Equal(OtpVerificationResult.Success, sut.Verify(user, OtpPurpose.PasswordReset, code));
    }

    [Fact]
    public void Verify_LocksTheCode_AfterMaxAttempts()
    {
        var sut = CreateSut();
        var user = new User();
        var code = sut.Issue(user, OtpPurpose.PasswordReset);

        for (var i = 0; i < _options.MaxAttempts - 1; i++)
            Assert.Equal(OtpVerificationResult.Invalid, sut.Verify(user, OtpPurpose.PasswordReset, WrongCode(code)));

        Assert.Equal(OtpVerificationResult.TooManyAttempts, sut.Verify(user, OtpPurpose.PasswordReset, WrongCode(code)));
        Assert.Null(user.OtpCodeHash);
        Assert.Equal(OtpVerificationResult.Invalid, sut.Verify(user, OtpPurpose.PasswordReset, code));
    }

    [Fact]
    public void Verify_RejectsExpiredCode()
    {
        var sut = CreateSut();
        var user = new User();
        var code = sut.Issue(user, OtpPurpose.PasswordReset);

        _time.Now = _time.Now.AddMinutes(10);

        Assert.Equal(OtpVerificationResult.Expired, sut.Verify(user, OtpPurpose.PasswordReset, code));
        Assert.Null(user.OtpCodeHash);
    }

    [Fact]
    public void Issue_ReplacesThePreviousCode()
    {
        var sut = CreateSut();
        var user = new User();
        var first = sut.Issue(user, OtpPurpose.PasswordReset);
        sut.Verify(user, OtpPurpose.PasswordReset, WrongCode(first));

        var second = sut.Issue(user, OtpPurpose.PasswordReset);

        Assert.Equal(0, user.OtpAttemptCount);
        if (first != second)
            Assert.Equal(OtpVerificationResult.Invalid, sut.Verify(user, OtpPurpose.PasswordReset, first));
        Assert.Equal(OtpVerificationResult.Success, sut.Verify(user, OtpPurpose.PasswordReset, second));
    }

    [Fact]
    public void CanIssue_BlocksResendDuringCooldown_ForTheSamePurpose()
    {
        var sut = CreateSut();
        var user = new User();
        sut.Issue(user, OtpPurpose.PasswordReset);

        Assert.False(sut.CanIssue(user, OtpPurpose.PasswordReset));
        Assert.True(sut.CanIssue(user, OtpPurpose.EmailVerification));

        _time.Now = _time.Now.AddSeconds(_options.ResendCooldownSeconds);

        Assert.True(sut.CanIssue(user, OtpPurpose.PasswordReset));
    }

    [Fact]
    public void CanIssue_AllowsANewCode_WhenNoneIsPending()
    {
        Assert.True(CreateSut().CanIssue(new User(), OtpPurpose.PasswordReset));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("12345")]
    [InlineData("abcdef")]
    public void Verify_RejectsMalformedCodes(string input)
    {
        var sut = CreateSut();
        var user = new User();
        sut.Issue(user, OtpPurpose.PasswordReset);

        Assert.Equal(OtpVerificationResult.Invalid, sut.Verify(user, OtpPurpose.PasswordReset, input));
    }
}
