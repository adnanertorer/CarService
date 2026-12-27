using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Application.Features.Users.ExceptionMessages;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.Users.Commands.Update;

public record ApproveResetPasswordCommand(string OtpCode, string NewPassword) : IRequest<Poseidon.Core.Application.Wrappers.Response<bool>>;

public class ApproveResetPasswordCommandHandler(IUnitOfWork unitOfWork, IPasswordHasher passwordHasher) : IRequestHandler<ApproveResetPasswordCommand, Poseidon.Core.Application.Wrappers.Response<bool>>
{
    public async Task<Poseidon.Core.Application.Wrappers.Response<bool>> Handle(ApproveResetPasswordCommand request, CancellationToken cancellationToken)
    {
        var user = await unitOfWork.Users.GetUserByOtpCodeAsync(request.OtpCode, cancellationToken);

        if (user is null)
        {
            return Poseidon.Core.Application.Wrappers.Response<bool>.Fail(BusinessExceptionMessages.OtpInvalid);
        }

        user.Password = passwordHasher.Hash(request.NewPassword);
        user.OtpCode = null; 
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Poseidon.Core.Application.Wrappers.Response<bool>.Success(true, "Parola başarıyla sıfırlandı.");
    }
}
