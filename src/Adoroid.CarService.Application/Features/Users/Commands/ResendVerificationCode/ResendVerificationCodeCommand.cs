using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Application.Features.Users.ExceptionMessages;
using Adoroid.CarService.Application.Features.Users.Templates;
using Adoroid.CarService.Domain.Enums;
using MassTransit;
using Microsoft.Extensions.Logging;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.Users.Commands.ResendVerificationCode;

public record ResendVerificationCodeCommand(string Email) : IRequest<Poseidon.Core.Application.Wrappers.Response<bool>>;

public class ResendVerificationCodeCommandHandler(IUnitOfWork unitOfWork, IOtpService otpService, IPublishEndpoint publishEndpoint,
    ILogger<ResendVerificationCodeCommandHandler> logger) : IRequestHandler<ResendVerificationCodeCommand, Poseidon.Core.Application.Wrappers.Response<bool>>
{
    public async Task<Poseidon.Core.Application.Wrappers.Response<bool>> Handle(ResendVerificationCodeCommand request, CancellationToken cancellationToken)
    {
        var user = await unitOfWork.Users.GetUserWithEmailAddress(request.Email, cancellationToken);

        // Same answer for unknown and already confirmed addresses, so this endpoint can't be used to find registered e-mails.
        if (user is null || user.EmailConfirmed)
            return Poseidon.Core.Application.Wrappers.Response<bool>.Success(true, BusinessExceptionMessages.VerificationCodeResent);

        if (!otpService.CanIssue(user, OtpPurpose.EmailVerification))
        {
            logger.LogInformation("Doğrulama kodu bekleme süresi dolmadan tekrar istendi. UserId: {UserId}", user.Id);
            return Poseidon.Core.Application.Wrappers.Response<bool>.Success(true, BusinessExceptionMessages.VerificationCodeResent);
        }

        var otpCode = otpService.Issue(user, OtpPurpose.EmailVerification);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await publishEndpoint.Publish(VerificationEmail.Create(user.Email, otpCode), cancellationToken);

        logger.LogInformation("Doğrulama kodu yeniden gönderildi. UserId: {UserId}", user.Id);

        return Poseidon.Core.Application.Wrappers.Response<bool>.Success(true, BusinessExceptionMessages.VerificationCodeResent);
    }
}
