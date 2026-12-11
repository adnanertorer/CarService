using Adoroid.CarService.Application.Common.Reporting;
using Adoroid.CarService.Application.Features.Stock.ExceptionMessages;
using FluentValidation;

namespace Adoroid.CarService.Application.Features.Stock.Commands.PostHistoricalPurchasePayment.Validators;

public sealed class PostHistoricalPurchasePaymentCommandValidator : AbstractValidator<PostHistoricalPurchasePaymentCommand>
{
    public PostHistoricalPurchasePaymentCommandValidator()
    {
        RuleFor(request => request.Input).Must(input => input.RequestId != Guid.Empty && input.CashAccountId != Guid.Empty &&
                ReportingPeriod.IsValidPastDate(input.PaymentDate) && (input.Description?.Trim().Length ?? 0) <= 250)
            .WithMessage(BusinessExceptionMessages.InvalidHistoricalPurchasePayment);
    }
}
