using Adoroid.CarService.Application;
using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Application.Common.Dtos.Auth;
using Adoroid.CarService.Application.Common.Security;
using Adoroid.CarService.Application.Features.Users.Dtos;
using Adoroid.CarService.Persistence;
using Poseidon.Core.Application.Wrappers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;

namespace Adoroid.CarService.Infrastructure.Auth;

public class TokenHandler : ITokenHandler
{
    private readonly TokenOptions _tokenOptions;
    private readonly CarServiceDbContext _dbContext;
    public TokenHandler(IOptions<TokenOptions> tokenOptions, CarServiceDbContext dbContext)
    {
        _tokenOptions = tokenOptions.Value;
        _dbContext = dbContext;
    }

    public async Task<Response<AccesTokenDto>> CreateAccessToken(UserDto user, CancellationToken cancellationToken)
    {
        var accessTokenExpiration = DateTime.UtcNow.AddMinutes(_tokenOptions.AccessTokenExpiration);
        var refreshTokenExpiration = DateTime.UtcNow.AddMinutes(_tokenOptions.RefreshTokenExpiration);
        var securityKey = SignHandler.GetSecurityKey(_tokenOptions.SecurityKey);
        var signingCredentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256Signature);
        var jwtSecurityToken = new JwtSecurityToken(
            issuer: _tokenOptions.Issuer, audience: _tokenOptions.Audience, expires: accessTokenExpiration,
            notBefore: DateTime.UtcNow, signingCredentials: signingCredentials, claims: GetClaims(user));
        var handler = new JwtSecurityTokenHandler();
        var token = handler.WriteToken(jwtSecurityToken);
        var accessToken = new AccesTokenDto
        {
            Token = token,
            RefreshToken = CreateRefreshToken(),
            Expiration = accessTokenExpiration,
            RefreshTokenExpiration = refreshTokenExpiration,
            FullName = user.Name + " " + user.Surname,
            UserId = user.Id,
            TenantId = user.TenantId
        };
        user.RefreshToken = accessToken.RefreshToken;
        user.RefreshTokenEndDate = refreshTokenExpiration;

        var userEntity = await _dbContext.Users.FirstOrDefaultAsync(i => i.Id == user.Id, cancellationToken);
        if(userEntity is null)
            return Response<AccesTokenDto>.Fail("User not found");

        // Only the hash is stored; a database leak doesn't hand out usable refresh tokens.
        userEntity.RefreshToken = RefreshTokenHasher.Hash(accessToken.RefreshToken);
        userEntity.RefreshTokenExpr = refreshTokenExpiration;

        _dbContext.Entry(userEntity).State = Microsoft.EntityFrameworkCore.EntityState.Modified;
        _dbContext.Users.Update(userEntity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Response<AccesTokenDto>.Success(accessToken, "Access token created successfully");
    }

    private static string CreateRefreshToken()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
    }

    private static List<Claim> GetClaims(UserDto user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(ClaimTypes.Name, $"{ user.Name} { user.Surname }"),
            new(CurrentUser.TenantClaim, user.TenantId.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new("user_type", "company")
        };

        return claims;
    }

    public void RevokeRefreshToken(UserDto user)
    {
        user.RefreshToken = null;
    }
}
