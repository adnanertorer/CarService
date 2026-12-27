using Adoroid.CarService.Application.Common.ValidationMessages;
using Adoroid.CarService.Application.Features.Users.ExceptionMessages;
using FluentValidation;

namespace Adoroid.CarService.Application.Features.Users.Commands.Update.Validators;

public class ApproveResetPasswordCommandValidator : AbstractValidator<ApproveResetPasswordCommand>
{
    public ApproveResetPasswordCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage(string.Format(ValidationMessages.Required, "E-posta"))
            .EmailAddress().WithMessage(string.Format(ValidationMessages.Email, "E-posta"));

        RuleFor(x => x.OtpCode)
            .NotEmpty().WithMessage(string.Format(ValidationMessages.Required, "Doğrulama kodu"))
            .Matches(@"^\d{6}$").WithMessage(BusinessExceptionMessages.OtpFormatInvalid);

        RuleFor(x => x.NewPassword)
            .NotEmpty().WithMessage("Yeni şifre boş olamaz.")
            .MinimumLength(8).WithMessage("Yeni şifre en az 8 karakter olmalıdır.");
    }
}
