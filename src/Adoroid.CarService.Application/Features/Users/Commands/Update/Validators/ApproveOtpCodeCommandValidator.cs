using Adoroid.CarService.Application.Common.ValidationMessages;
using Adoroid.CarService.Application.Features.Users.ExceptionMessages;
using FluentValidation;

namespace Adoroid.CarService.Application.Features.Users.Commands.Update.Validators;

public class ApproveOtpCodeCommandValidator : AbstractValidator<ApproveOtpCodeCommand>
{
    public ApproveOtpCodeCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage(string.Format(ValidationMessages.Required, "E-posta"))
            .EmailAddress().WithMessage(string.Format(ValidationMessages.Email, "E-posta"));

        RuleFor(x => x.OtpCode)
            .NotEmpty().WithMessage(string.Format(ValidationMessages.Required, "Doğrulama kodu"))
            .Matches(@"^\d{6}$").WithMessage(BusinessExceptionMessages.OtpFormatInvalid);
    }
}
