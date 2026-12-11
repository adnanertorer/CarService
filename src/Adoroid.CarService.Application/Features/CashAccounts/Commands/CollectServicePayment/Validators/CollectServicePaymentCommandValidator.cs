using Adoroid.CarService.Application.Features.CashAccounts.ExceptionMessages;
using Adoroid.CarService.Application.Common.Reporting;
using FluentValidation;

namespace Adoroid.CarService.Application.Features.CashAccounts.Commands.CollectServicePayment.Validators;

public sealed class CollectServicePaymentCommandValidator : AbstractValidator<CollectServicePaymentCommand>
{
    public CollectServicePaymentCommandValidator()
    {
        RuleFor(request => request.Input).Must(input => input.CashAccountId != Guid.Empty &&
                input.RequestId != Guid.Empty && input.Amount > 0 && input.Amount <= 9_999_999_999_999_999.99m &&
                decimal.Round(input.Amount, 2) == input.Amount && (input.Description?.Trim().Length ?? 0) <= 250)
            .WithMessage(BusinessExceptionMessages.InvalidCollection);
        RuleFor(request => request.Input.PaymentDate)
            .Must(date => !date.HasValue || ReportingPeriod.IsValidPastDate(date.Value))
            .WithMessage(BusinessExceptionMessages.InvalidCollectionDate);
    }
}
