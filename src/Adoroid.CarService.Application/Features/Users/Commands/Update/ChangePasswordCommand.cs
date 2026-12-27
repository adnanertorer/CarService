using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Application.Common.Extensions;
using Adoroid.CarService.Application.Features.Users.ExceptionMessages;
using Adoroid.CarService.Domain.Enums;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.Users.Commands.Update;

public record ChangePasswordCommand(string OldPassword, string NewPassword) : IRequest<Poseidon.Core.Application.Wrappers.Response<bool>>;

public class ChangePasswordCommandHandler(ICurrentUser currentUser, IUnitOfWork unitOfWork, IPasswordHasher passwordHasher) : IRequestHandler<ChangePasswordCommand, Poseidon.Core.Application.Wrappers.Response<bool>>
{
    public async Task<Poseidon.Core.Application.Wrappers.Response<bool>> Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.ValidUserId();

        var user = await unitOfWork.Users.GetUserById(userId, cancellationToken);
        if (user == null)
        {
            return Poseidon.Core.Application.Wrappers.Response<bool>.Fail(BusinessExceptionMessages.UserNotFound);
        }

        if (passwordHasher.Verify(user.Password, request.OldPassword) == PasswordVerificationResult.Failed)
        {
            return Poseidon.Core.Application.Wrappers.Response<bool>.Fail(BusinessExceptionMessages.OldPasswordIsIncorrect);
        }

        user.Password = passwordHasher.Hash(request.NewPassword);

        // Sessions on other devices end once their access token expires.
        user.RefreshToken = null;
        user.RefreshTokenExpr = null;

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Poseidon.Core.Application.Wrappers.Response<bool>.Success(true);
    }
}