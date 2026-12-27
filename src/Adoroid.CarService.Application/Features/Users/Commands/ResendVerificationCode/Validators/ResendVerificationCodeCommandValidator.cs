using Adoroid.CarService.Application.Common.ValidationMessages;
using FluentValidation;

namespace Adoroid.CarService.Application.Features.Users.Commands.ResendVerificationCode.Validators;

public class ResendVerificationCodeCommandValidator : AbstractValidator<ResendVerificationCodeCommand>
{
    public ResendVerificationCodeCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage(string.Format(ValidationMessages.Required, "E-posta"))
            .EmailAddress().WithMessage(string.Format(ValidationMessages.Email, "E-posta"));
    }
}
