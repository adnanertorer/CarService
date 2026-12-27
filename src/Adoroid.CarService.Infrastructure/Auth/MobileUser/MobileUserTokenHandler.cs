using Adoroid.CarService.Application;
using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Application.Common.Dtos.Auth;
using Adoroid.CarService.Application.Common.Security;
using Adoroid.CarService.Application.Features.MobileUsers.Dtos;
using Adoroid.CarService.Persistence;
using Poseidon.Core.Application.Wrappers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;

namespace Adoroid.CarService.Infrastructure.Auth.MobileUser;

public class MobileUserTokenHandler : IMobileUserTokenHandler
{
    private readonly MobileTokenOptions _tokenOptions;
    private readonly CarServiceDbContext _dbContext;
     public MobileUserTokenHandler(IOptions<MobileTokenOptions> tokenOptions, CarServiceDbContext dbContext)
    {
        _tokenOptions = tokenOptions.Value;
        _dbContext = dbContext;
    }

    public async Task<Response<MobileUserAccessTokenDto>> CreateAccessToken(MobileUserDto user, CancellationToken cancellationToken)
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
        var accessToken = new MobileUserAccessTokenDto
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

        var userEntity = await _dbContext.MobileUsers.FirstOrDefaultAsync(i => i.Id == user.Id, cancellationToken);
        if(userEntity is null)
            return Response<MobileUserAccessTokenDto>.Fail("User not found");

        // Only the hash is stored; a database leak doesn't hand out usable refresh tokens.
        userEntity.RefreshToken = RefreshTokenHasher.Hash(accessToken.RefreshToken);
        userEntity.RefreshTokenExpr = refreshTokenExpiration;

        _dbContext.Entry(userEntity).State = Microsoft.EntityFrameworkCore.EntityState.Modified;
        _dbContext.MobileUsers.Update(userEntity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Response<MobileUserAccessTokenDto>.Success(accessToken, "Access token created successfully");
    }

    private static string CreateRefreshToken()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
    }

    private static List<Claim> GetClaims(MobileUserDto user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(ClaimTypes.Name, $"{ user.Name} { user.Surname }"),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new("user_type", "mobileUser"),
            new(CurrentUser.TenantClaim, user.TenantId.ToString())
        };

        return claims;
    }

    public void RevokeRefreshToken(MobileUserDto user)
    {
        user.RefreshToken = null;
    }
}