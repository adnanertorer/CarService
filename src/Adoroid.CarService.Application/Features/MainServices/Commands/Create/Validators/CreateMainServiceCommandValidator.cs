using Adoroid.CarService.Application.Common.ValidationMessages;
using FluentValidation;

namespace Adoroid.CarService.Application.Features.MainServices.Commands.Create.Validators;

public class CreateMainServiceCommandValidator : AbstractValidator<CreateMainServiceCommand>
{
    public CreateMainServiceCommandValidator()
    {
        RuleFor(x => x.VehicleId)
            .NotNull()
            .WithMessage(string.Format(ValidationMessages.Required, "Araç bilgisi"));

        RuleFor(x => x.ServiceDate)
            .NotEmpty()
            .WithMessage(string.Format(ValidationMessages.Required, "Servis tarihi"))
            .Must(date => MainServiceCalendar.GetDay(date) >= MainServiceCalendar.GetDay(DateTime.UtcNow))
            .WithMessage("Servis tarihi bugünden önce olamaz.");

        RuleFor(x => x.Description)
           .MaximumLength(250)
           .WithMessage(string.Format(ValidationMessages.MaxLength, "Açıklama", "250"))
           .When(x => !string.IsNullOrEmpty(x.Description));

        RuleFor(x => x.Kilometer)
            .NotNull()
            .WithMessage(string.Format(ValidationMessages.Required, "Kilometre"))
            .GreaterThan(0)
            .WithMessage(string.Format(ValidationMessages.GreaterThanZero, "Kilometre"))
            .When(x => x.Kilometer > 0);
    }
}
