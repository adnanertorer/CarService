using Adoroid.CarService.Application.Common.Security;

namespace Adoroid.CarService.Application.Tests.AuthTests;

public class RefreshTokenHasherTests
{
    [Fact]
    public void Hash_IsDeterministic_SoTokensCanBeLookedUp()
    {
        Assert.Equal(RefreshTokenHasher.Hash("token-value"), RefreshTokenHasher.Hash("token-value"));
    }

    [Fact]
    public void Hash_DiffersFromTheTokenAndBetweenTokens()
    {
        var hash = RefreshTokenHasher.Hash("token-a");

        Assert.NotEqual("token-a", hash);
        Assert.NotEqual(hash, RefreshTokenHasher.Hash("token-b"));
    }

    [Fact]
    public void Hash_FitsTheRefreshTokenColumn()
    {
        var hash = RefreshTokenHasher.Hash(Convert.ToBase64String(new byte[32]));

        Assert.Equal(64, hash.Length);
        Assert.True(hash.Length <= 150);
    }
}
