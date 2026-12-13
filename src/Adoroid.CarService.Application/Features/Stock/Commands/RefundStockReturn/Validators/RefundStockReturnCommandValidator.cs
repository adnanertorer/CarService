using Adoroid.CarService.Application.Features.Stock.ExceptionMessages;
using FluentValidation;

namespace Adoroid.CarService.Application.Features.Stock.Commands.RefundStockReturn.Validators;

public sealed class RefundStockReturnCommandValidator : AbstractValidator<RefundStockReturnCommand>
{
    public RefundStockReturnCommandValidator()
    {
        RuleFor(request => request.Input).Must(input => input.RequestId != Guid.Empty && input.CashAccountId != Guid.Empty)
            .WithMessage(BusinessExceptionMessages.ReturnRefundAccountRequired);
    }
}
