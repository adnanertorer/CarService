using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Application.Common.Dtos.Auth;
using Adoroid.CarService.Application.Common.Security;
using Adoroid.CarService.Application.Features.Users.Dtos;
using Adoroid.CarService.Application.Features.Users.ExceptionMessages;
using Poseidon.Core.Application.Wrappers;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.Users.Queries.GetRefreshToken;

public record CreateAccessTokenByRefreshTokenQuery(string RefreshToken) : IRequest<Response<AccesTokenDto>>;

public class CreateAccessTokenByRefreshTokenQueryHandler(IUnitOfWork unitOfWork, ITokenHandler tokenHandler) : IRequestHandler<CreateAccessTokenByRefreshTokenQuery, Response<AccesTokenDto>>
{
    public async Task<Response<AccesTokenDto>> Handle(CreateAccessTokenByRefreshTokenQuery request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            return Response<AccesTokenDto>.Fail(BusinessExceptionMessages.InvalidRefreshToken);

        var user = await unitOfWork.Users.GetUserByRefreshToken(RefreshTokenHasher.Hash(request.RefreshToken), cancellationToken);

        if (user is null)
            return Response<AccesTokenDto>.Fail(BusinessExceptionMessages.InvalidRefreshToken);

        if (user.IsActive != true || user.RefreshTokenExpr is null)
        {
            await RevokeAsync(user, cancellationToken);
            return Response<AccesTokenDto>.Fail(BusinessExceptionMessages.InvalidRefreshToken);
        }

        if (user.RefreshTokenExpr.Value <= DateTime.UtcNow)
        {
            await RevokeAsync(user, cancellationToken);
            return Response<AccesTokenDto>.Fail(BusinessExceptionMessages.RefreshTokenExpired);
        }

        var userToCompany = await unitOfWork.Users.GetUserToCompany(user.Id, cancellationToken);

        if (userToCompany is null)
            return Response<AccesTokenDto>.Fail(BusinessExceptionMessages.CompanyNotFound);

        // Rotation: a new refresh token replaces the presented one, so each refresh token can be used only once.
        var accessTokenResponse = await tokenHandler.CreateAccessToken(new UserDto
        {
            Email = user.Email,
            Id = user.Id,
            Name = user.Name,
            Surname = user.Surname,
            TenantId = userToCompany.TenantId
        }, cancellationToken);

        return accessTokenResponse is { Succeeded: true, Data: not null }
             ? Response<AccesTokenDto>.Success(accessTokenResponse.Data)
             : Response<AccesTokenDto>.Fail(BusinessExceptionMessages.InvalidRefreshToken);
    }

    private async Task RevokeAsync(Domain.Entities.User user, CancellationToken cancellationToken)
    {
        user.RefreshToken = null;
        user.RefreshTokenExpr = null;
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
