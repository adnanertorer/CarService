using Adoroid.CarService.Application.Features.Stock.ExceptionMessages;
using FluentValidation;
using Adoroid.CarService.Application.Features.Stock.Commands.Validators;
namespace Adoroid.CarService.Application.Features.Stock.Commands.CreateStockItem.Validators;

public sealed class CreateStockItemCommandValidator : AbstractValidator<CreateStockItemCommand>
{
    public CreateStockItemCommandValidator()
    {
        RuleFor(request => request.Input).SetValidator(new StockItemValidation(false));
    }
}
