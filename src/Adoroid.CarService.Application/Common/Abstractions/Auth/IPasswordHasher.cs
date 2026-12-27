using Adoroid.CarService.Domain.Enums;

namespace Adoroid.CarService.Application.Common.Abstractions.Auth;

public interface IPasswordHasher
{
    string Hash(string password);

    /// <summary>
    /// Verifies a password against the stored value. Returns <see cref="PasswordVerificationResult.SuccessRehashNeeded"/>
    /// when the stored value uses an outdated format (legacy AES or fewer iterations) and should be replaced with <see cref="Hash"/>.
    /// </summary>
    PasswordVerificationResult Verify(string storedPassword, string providedPassword);
}
