using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Application.Common.Records;
using Adoroid.CarService.Application.Features.Users.ExceptionMessages;
using Adoroid.CarService.Application.Features.Users.Templates;
using Adoroid.CarService.Domain.Enums;
using MassTransit;
using Microsoft.Extensions.Logging;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.Users.Queries.ResetPassword;

public record ResetPasswordRequestQuery(string Email) : IRequest<Poseidon.Core.Application.Wrappers.Response<bool>>;

public class ResetPasswordRequestQueryHandler(IUnitOfWork unitOfWork, IOtpService otpService, IPublishEndpoint publishEndpoint, ILogger<ResetPasswordRequestQueryHandler> logger) : IRequestHandler<ResetPasswordRequestQuery, Poseidon.Core.Application.Wrappers.Response<bool>>
{
    public async Task<Poseidon.Core.Application.Wrappers.Response<bool>> Handle(ResetPasswordRequestQuery request, CancellationToken cancellationToken)
    {
        var user = await unitOfWork.Users.GetUserWithEmailAddress(request.Email, cancellationToken);

        // Answer the same way whether or not the account exists, so this endpoint can't be used to find registered e-mails.
        if (user is null)
        {
            logger.LogInformation("Kayıtlı olmayan bir e-posta adresi için parola sıfırlama talebi alındı.");
            return Poseidon.Core.Application.Wrappers.Response<bool>.Success(true, BusinessExceptionMessages.PasswordResetRequested);
        }

        if (!otpService.CanIssue(user, OtpPurpose.PasswordReset))
        {
            logger.LogInformation("Parola sıfırlama kodu bekleme süresi dolmadan tekrar istendi. UserId: {UserId}", user.Id);
            return Poseidon.Core.Application.Wrappers.Response<bool>.Success(true, BusinessExceptionMessages.PasswordResetRequested);
        }

        var otpCode = otpService.Issue(user, OtpPurpose.PasswordReset);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Parola sıfırlama kodu oluşturuldu. UserId: {UserId}", user.Id);

        var mailBody = MailTemplates.GetPasswordResetEmailTemplate;
        mailBody = mailBody.Replace("{{OTP_CODE}}", otpCode)
            .Replace("{{ACTION_URL}}", "https://app.fixybear.com/reset-password")
            .Replace("{{SUPPORT_EMAIL}}", "info@fixybear.com")
            .Replace("{{CURRENT_YEAR}}", DateTime.UtcNow.Year.ToString())
            .Replace("{{PRIVACY_URL}}", "https://fixybear.com/privacy");

        var emailText = new SendMailRequest(new Common.Dtos.MailModel
        {
            Body = mailBody,
            IsBodyHtml = true,
            Recipient = user.Email,
            SenderDisplayName = "FixyBear",
            Subject = "FixyBear Parola Sıfırlama"
        });

        await publishEndpoint.Publish(emailText, cancellationToken);

        return Poseidon.Core.Application.Wrappers.Response<bool>.Success(true, BusinessExceptionMessages.PasswordResetRequested);
    }
}
