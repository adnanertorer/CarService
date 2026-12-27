using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Application.Common.Dtos.Auth;
using Adoroid.CarService.Application.Features.MobileUsers.Dtos;
using Adoroid.CarService.Application.Features.MobileUsers.ExceptionMessages;
using Adoroid.CarService.Domain.Enums;
using Poseidon.Core.Application.Wrappers;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.MobileUsers.Queries.Login;

public record MobileUserLoginQuery(string Email, string Password) : IRequest<Response<MobileUserAccessTokenDto>>;

public class MobileUserLoginQueryHandler(IUnitOfWork unitOfWork, IMobileUserTokenHandler tokenHandler, IPasswordHasher passwordHasher)
    : IRequestHandler<MobileUserLoginQuery, Response<MobileUserAccessTokenDto>>{
    public async Task<Response<MobileUserAccessTokenDto>> Handle(MobileUserLoginQuery request, CancellationToken cancellationToken)
    {
        var user = await unitOfWork.MobileUsers.GetByEmailAsync(request.Email, asNoTracking: false, cancellationToken: cancellationToken);

        if (user is null)
            return Response<MobileUserAccessTokenDto>.Fail(BusinessExceptionMessages.UserNotFound);

        var verification = passwordHasher.Verify(user.Password, request.Password);
        if (verification == PasswordVerificationResult.Failed)
            return Response<MobileUserAccessTokenDto>.Fail(BusinessExceptionMessages.UserNotFound);

        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.Password = passwordHasher.Hash(request.Password);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        var accessToken = await tokenHandler.CreateAccessToken(new MobileUserDto
        {
            Id = user.Id,
            TenantId = user.TenantId,
            Name = user.Name,
            Surname = user.Surname,
            Email = user.Email,
        }, cancellationToken);

        if (accessToken is not { Succeeded: true, Data: not null })
            return Response<MobileUserAccessTokenDto>.Fail(BusinessExceptionMessages.LoginFailed);

        return Response<MobileUserAccessTokenDto>.Success(accessToken.Data);
    }
}
