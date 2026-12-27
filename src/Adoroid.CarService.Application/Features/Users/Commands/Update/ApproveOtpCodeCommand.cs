using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Domain.Enums;
using Poseidon.Core.Application.Contracts;
using Adoroid.CarService.Application.Features.Users.ExceptionMessages;

namespace Adoroid.CarService.Application.Features.Users.Commands.Update;

public record ApproveOtpCodeCommand(string Email, string OtpCode) : IRequest<Poseidon.Core.Application.Wrappers.Response<bool>>;

public class ApproveOtpCodeCommandHandler(IUnitOfWork unitOfWork, IOtpService otpService) : IRequestHandler<ApproveOtpCodeCommand, Poseidon.Core.Application.Wrappers.Response<bool>>
{
    public async Task<Poseidon.Core.Application.Wrappers.Response<bool>> Handle(ApproveOtpCodeCommand request, CancellationToken cancellationToken)
    {
        var user = await unitOfWork.Users.GetUserWithEmailAddress(request.Email, cancellationToken);

        if (user is null)
            return Poseidon.Core.Application.Wrappers.Response<bool>.Fail(BusinessExceptionMessages.OtpInvalid);

        var verification = otpService.Verify(user, OtpPurpose.EmailVerification, request.OtpCode);
        if (verification != OtpVerificationResult.Success)
        {
            // Persist the failed attempt so the attempt limit holds across requests.
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Poseidon.Core.Application.Wrappers.Response<bool>.Fail(OtpVerificationMessages.For(verification));
        }

        user.EmailConfirmed = true;

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Poseidon.Core.Application.Wrappers.Response<bool>.Success(true);
    }
}
