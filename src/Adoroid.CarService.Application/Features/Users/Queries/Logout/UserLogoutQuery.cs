using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Application.Features.Users.ExceptionMessages;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.Users.Queries.Logout;

public record UserLogoutQuery : IRequest<Poseidon.Core.Application.Wrappers.Response<bool>>;

public class UserLogoutQueryHandler(ICurrentUser currentUser, IUnitOfWork unitOfWork) : IRequestHandler<UserLogoutQuery, Poseidon.Core.Application.Wrappers.Response<bool>>
{
    public async Task<Poseidon.Core.Application.Wrappers.Response<bool>> Handle(UserLogoutQuery request, CancellationToken cancellationToken)
    {
        var user = await unitOfWork.Users.GetUserById(Guid.Parse(currentUser.Id!), cancellationToken);

        if(user == null)
            return Poseidon.Core.Application.Wrappers.Response<bool>.Fail(BusinessExceptionMessages.UserNotFound);

        user.RefreshToken = null;
        user.RefreshTokenExpr = null;

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new Poseidon.Core.Application.Wrappers.Response<bool> { Data = true, Succeeded = true, Message = "User logged out successfully."  };
    }
}
