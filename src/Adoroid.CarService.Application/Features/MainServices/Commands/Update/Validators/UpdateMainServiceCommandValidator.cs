using Adoroid.CarService.Application.Common.ValidationMessages;
using FluentValidation;
using Adoroid.CarService.Application.Features.MainServices.ExceptionMessages;

namespace Adoroid.CarService.Application.Features.MainServices.Commands.Update.Validators;

public class UpdateMainServiceCommandValidator : AbstractValidator<UpdateMainServiceCommand>
{
    public UpdateMainServiceCommandValidator()
    {
        RuleFor(x => x.Invoice).Must(invoice => invoice is null || (invoice.VatIncluded.HasValue &&
                (invoice.Lines is { } lines
                    ? invoice.VatRate is null && lines.Count > 0 &&
                        lines.All(line => line is not null && line.ServiceItemId != Guid.Empty && Enum.IsDefined(line.VatRate)) &&
                        lines.Select(line => line.ServiceItemId).Distinct().Count() == lines.Count
                    : invoice.VatRate.HasValue && Enum.IsDefined(invoice.VatRate.Value))))
            .WithMessage(BusinessExceptionMessages.InvalidInvoiceOptions);

        RuleFor(x => x.Id)
          .NotNull()
          .WithMessage(string.Format(ValidationMessages.Required, "Id bilgisi"));

        RuleFor(x => x.VehicleId)
           .NotNull()
           .WithMessage(string.Format(ValidationMessages.Required, "Araç bilgisi"));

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
