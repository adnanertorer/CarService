using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Application.Common.Dtos.Auth;
using Adoroid.CarService.Application.Common.Security;
using Adoroid.CarService.Application.Features.MobileUsers.Dtos;
using Adoroid.CarService.Application.Features.MobileUsers.ExceptionMessages;
using Poseidon.Core.Application.Wrappers;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.MobileUsers.Queries.GetRefreshToken;

public record GetMobileUserAccessTokenByRefreshToken(string RefreshToken) : IRequest<Response<MobileUserAccessTokenDto>>;

public class GetMobileUserAccessTokenByRefreshTokenHandler(IUnitOfWork unitOfWork, IMobileUserTokenHandler tokenHandler) 
    : IRequestHandler<GetMobileUserAccessTokenByRefreshToken, Response<MobileUserAccessTokenDto>>
{
    public async Task<Response<MobileUserAccessTokenDto>> Handle(GetMobileUserAccessTokenByRefreshToken request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            return Response<MobileUserAccessTokenDto>.Fail(BusinessExceptionMessages.InvalidRefreshToken);

        var user = await unitOfWork.MobileUsers.GetByRefreshTokenAsync(RefreshTokenHasher.Hash(request.RefreshToken), asNoTracking: false, cancellationToken: cancellationToken);

        if (user is null)
            return Response<MobileUserAccessTokenDto>.Fail(BusinessExceptionMessages.InvalidRefreshToken);

        if (user.RefreshTokenExpr is null || user.RefreshTokenExpr.Value <= DateTime.UtcNow)
        {
            var expired = user.RefreshTokenExpr is not null;
            user.RefreshTokenExpr = null;
            user.RefreshToken = null;
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return Response<MobileUserAccessTokenDto>.Fail(expired
                ? BusinessExceptionMessages.RefreshTokenExpired
                : BusinessExceptionMessages.InvalidRefreshToken);
        }

        // Rotation: a new refresh token replaces the presented one, so each refresh token can be used only once.
        var accessTokenResponse = await tokenHandler.CreateAccessToken(new MobileUserDto
        {
            Email = user.Email,
            Id = user.Id,
            TenantId = user.TenantId,
            Name = user.Name,
            Surname = user.Surname
        }, cancellationToken);

        return accessTokenResponse is { Succeeded: true, Data: not null }
             ? Response<MobileUserAccessTokenDto>.Success(accessTokenResponse.Data)
             : Response<MobileUserAccessTokenDto>.Fail(BusinessExceptionMessages.InvalidRefreshToken);
    }
}
