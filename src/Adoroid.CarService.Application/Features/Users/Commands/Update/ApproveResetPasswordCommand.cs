using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Application.Features.Users.ExceptionMessages;
using Adoroid.CarService.Domain.Enums;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.Users.Commands.Update;

public record ApproveResetPasswordCommand(string Email, string OtpCode, string NewPassword) : IRequest<Poseidon.Core.Application.Wrappers.Response<bool>>;

public class ApproveResetPasswordCommandHandler(IUnitOfWork unitOfWork, IPasswordHasher passwordHasher, IOtpService otpService) : IRequestHandler<ApproveResetPasswordCommand, Poseidon.Core.Application.Wrappers.Response<bool>>
{
    public async Task<Poseidon.Core.Application.Wrappers.Response<bool>> Handle(ApproveResetPasswordCommand request, CancellationToken cancellationToken)
    {
        var user = await unitOfWork.Users.GetUserWithEmailAddress(request.Email, cancellationToken);

        if (user is null)
        {
            return Poseidon.Core.Application.Wrappers.Response<bool>.Fail(BusinessExceptionMessages.OtpInvalid);
        }

        var verification = otpService.Verify(user, OtpPurpose.PasswordReset, request.OtpCode);
        if (verification != OtpVerificationResult.Success)
        {
            // Persist the failed attempt so the attempt limit holds across requests.
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Poseidon.Core.Application.Wrappers.Response<bool>.Fail(OtpVerificationMessages.For(verification));
        }

        user.Password = passwordHasher.Hash(request.NewPassword);
        user.EmailConfirmed = true;

        // A password reset ends existing sessions.
        user.RefreshToken = null;
        user.RefreshTokenExpr = null;

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Poseidon.Core.Application.Wrappers.Response<bool>.Success(true, BusinessExceptionMessages.PasswordResetSucceeded);
    }
}
