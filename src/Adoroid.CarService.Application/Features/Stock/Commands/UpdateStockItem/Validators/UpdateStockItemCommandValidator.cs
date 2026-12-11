using Adoroid.CarService.Application.Features.Stock.ExceptionMessages;
using FluentValidation;
using Adoroid.CarService.Application.Features.Stock.Commands.Validators;
namespace Adoroid.CarService.Application.Features.Stock.Commands.UpdateStockItem.Validators;

public sealed class UpdateStockItemCommandValidator : AbstractValidator<UpdateStockItemCommand>
{
    public UpdateStockItemCommandValidator()
    {
        RuleFor(request => request.Input).SetValidator(new StockItemValidation(true));
    }
}
