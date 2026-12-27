using Adoroid.CarService.Application.Common.Dtos;
using Adoroid.CarService.Application.Common.Records;

namespace Adoroid.CarService.Application.Features.Users.Templates;

public static class VerificationEmail
{
    public static SendMailRequest Create(string recipient, string otpCode)
    {
        var body = MailTemplates.GetVerificationEmailTemplate
            .Replace("{{OTP_CODE}}", otpCode)
            .Replace("{{ACTION_URL}}", "https://app.fixybear.com/opt-approve")
            .Replace("{{SUPPORT_EMAIL}}", "info@fixybear.com")
            .Replace("{{CURRENT_YEAR}}", DateTime.UtcNow.Year.ToString())
            .Replace("{{PRIVACY_URL}}", "https://fixybear.com/privacy");

        return new SendMailRequest(new MailModel
        {
            Body = body,
            IsBodyHtml = true,
            Recipient = recipient,
            SenderDisplayName = "FixyBear",
            Subject = "FixyBear Kayıt"
        });
    }
}
