using Adoroid.CarService.Domain.Enums;
using Adoroid.CarService.Infrastructure.Auth;
using System.Security.Cryptography;

namespace Adoroid.CarService.Application.Tests.AuthTests;

public class Pbkdf2PasswordHasherTests
{
    private readonly AesEncryptionHelper _legacyEncryption = new();

    private Pbkdf2PasswordHasher CreateSut() => new(_legacyEncryption);

    [Fact]
    public void Verify_ReturnsSuccess_ForCorrectPassword()
    {
        var sut = CreateSut();
        var hash = sut.Hash("Str0ng!Pass");

        Assert.Equal(PasswordVerificationResult.Success, sut.Verify(hash, "Str0ng!Pass"));
    }

    [Fact]
    public void Verify_ReturnsFailed_ForWrongPassword()
    {
        var sut = CreateSut();
        var hash = sut.Hash("Str0ng!Pass");

        Assert.Equal(PasswordVerificationResult.Failed, sut.Verify(hash, "str0ng!Pass"));
    }

    [Fact]
    public void Hash_UsesRandomSalt()
    {
        var sut = CreateSut();

        Assert.NotEqual(sut.Hash("same-password"), sut.Hash("same-password"));
    }

    [Fact]
    public void Hash_FitsThePasswordColumn()
    {
        var sut = CreateSut();
        var hash = sut.Hash(new string('x', 128));

        Assert.StartsWith(Pbkdf2PasswordHasher.Prefix + "$", hash);
        Assert.True(hash.Length <= 256, $"Hash length {hash.Length} exceeds the 256 character column.");
    }

    [Fact]
    public void Verify_AcceptsLegacyAesPassword_AndRequestsRehash()
    {
        var sut = CreateSut();
        var legacyStored = _legacyEncryption.Encrypt("OldPassword1");

        Assert.Equal(PasswordVerificationResult.SuccessRehashNeeded, sut.Verify(legacyStored, "OldPassword1"));
    }

    [Fact]
    public void Verify_RejectsWrongPassword_ForLegacyAesValue()
    {
        var sut = CreateSut();
        var legacyStored = _legacyEncryption.Encrypt("OldPassword1");

        Assert.Equal(PasswordVerificationResult.Failed, sut.Verify(legacyStored, "OldPassword2"));
    }

    [Fact]
    public void Verify_RequestsRehash_WhenIterationCountIsOutdated()
    {
        var sut = CreateSut();
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2("password", salt, 1_000, HashAlgorithmName.SHA512, 64);
        var stored = Pbkdf2PasswordHasher.Format(1_000, salt, hash);

        Assert.Equal(PasswordVerificationResult.SuccessRehashNeeded, sut.Verify(stored, "password"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("pbkdf2-sha512$")]
    [InlineData("pbkdf2-sha512$abc$AAAA$AAAA")]
    [InlineData("pbkdf2-sha512$1000$not base64!$AAAA")]
    [InlineData("pbkdf2-sha512$1000$$")]
    [InlineData("not-a-valid-legacy-value")]
    public void Verify_ReturnsFailed_ForMalformedStoredValues(string stored)
    {
        var sut = CreateSut();

        Assert.Equal(PasswordVerificationResult.Failed, sut.Verify(stored, "password"));
    }
}
