using Adoroid.CarService.Application.Features.Stock.ExceptionMessages;
using FluentValidation;

namespace Adoroid.CarService.Application.Features.Stock.Commands.ReturnStockPurchase.Validators;

public sealed class ReturnStockPurchaseCommandValidator : AbstractValidator<ReturnStockPurchaseCommand>
{
    public ReturnStockPurchaseCommandValidator()
    {
        RuleFor(request => request.Input).Must(input => input.RequestId != Guid.Empty &&
                input.Quantity is > 0 and <= 999_999_999_999.999m && decimal.Round(input.Quantity, 3) == input.Quantity &&
                (input.Note?.Trim().Length ?? 0) <= 250)
            .WithMessage(BusinessExceptionMessages.InvalidStockReturn);
    }
}
