using System.Security.Cryptography;
using System.Text;

namespace Adoroid.CarService.Application.Common.Security;

/// <summary>
/// Refresh tokens are 256-bit random values, so an unsalted SHA-256 is enough to store them safely
/// while still allowing a lookup by hash. Only the hash is persisted; the plain token goes to the client.
/// </summary>
public static class RefreshTokenHasher
{
    public static string Hash(string refreshToken)
    {
        ArgumentNullException.ThrowIfNull(refreshToken);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));
    }
}
