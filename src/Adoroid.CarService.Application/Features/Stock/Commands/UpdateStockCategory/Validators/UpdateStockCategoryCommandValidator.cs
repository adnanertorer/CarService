using Adoroid.CarService.Application.Features.Stock.ExceptionMessages;
using FluentValidation;

namespace Adoroid.CarService.Application.Features.Stock.Commands.UpdateStockCategory.Validators;

public sealed class UpdateStockCategoryCommandValidator : AbstractValidator<UpdateStockCategoryCommand>
{
    public UpdateStockCategoryCommandValidator()
    {
        RuleFor(request => request.Input.Name).Must(name => !string.IsNullOrWhiteSpace(name) && name.Trim().Length <= 80)
            .WithMessage(BusinessExceptionMessages.InvalidCategoryName);
    }
}
