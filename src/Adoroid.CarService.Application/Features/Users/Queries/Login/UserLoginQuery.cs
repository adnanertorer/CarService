using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Application.Common.Dtos.Auth;
using Adoroid.CarService.Application.Features.Users.Dtos;
using Adoroid.CarService.Application.Features.Users.ExceptionMessages;
using Adoroid.CarService.Domain.Enums;
using Poseidon.Core.Application.Wrappers;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.Users.Queries.Login;

public record UserLoginQuery(string Email, string Password) : IRequest<Response<AccesTokenDto>>;

public class UserLoginQueryHandler(IUnitOfWork unitOfWork, ITokenHandler tokenHandler, IPasswordHasher passwordHasher) : IRequestHandler<UserLoginQuery, Response<AccesTokenDto>>
{
    public async Task<Response<AccesTokenDto>> Handle(UserLoginQuery request, CancellationToken cancellationToken)
    {
        var user = await unitOfWork.Users.GetActiveUserWithEmail(request.Email, cancellationToken);

        if (user is null)
            return Response<AccesTokenDto>.Fail(BusinessExceptionMessages.InvalidCredentials);

        var verification = passwordHasher.Verify(user.Password, request.Password);
        if (verification == PasswordVerificationResult.Failed)
            return Response<AccesTokenDto>.Fail(BusinessExceptionMessages.InvalidCredentials);

        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.Password = passwordHasher.Hash(request.Password);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        if (!user.EmailConfirmed)
            return Response<AccesTokenDto>.Fail(BusinessExceptionMessages.EmailNotConfirmed);

        var membership = await unitOfWork.Users.GetUserToCompany(user.Id, cancellationToken);
        if (membership is null)
            return Response<AccesTokenDto>.Fail(BusinessExceptionMessages.InvalidCredentials);

        var accessToken = await tokenHandler.CreateAccessToken(new UserDto
        {
            Id = user.Id,
            TenantId = user.TenantId,
            Name = user.Name,
            Surname = user.Surname,
            Email = user.Email,
        }, cancellationToken);

        if (accessToken is not { Succeeded: true, Data: not null})
            return Response<AccesTokenDto>.Fail(BusinessExceptionMessages.LoginFailed);

        return Response<AccesTokenDto>.Success(accessToken.Data);
    }
}


