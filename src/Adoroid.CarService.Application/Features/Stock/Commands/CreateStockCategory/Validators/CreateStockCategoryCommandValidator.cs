using Adoroid.CarService.Application.Features.Stock.ExceptionMessages;
using FluentValidation;

namespace Adoroid.CarService.Application.Features.Stock.Commands.CreateStockCategory.Validators;

public sealed class CreateStockCategoryCommandValidator : AbstractValidator<CreateStockCategoryCommand>
{
    public CreateStockCategoryCommandValidator()
    {
        RuleFor(request => request.Input.Name).Must(name => !string.IsNullOrWhiteSpace(name) && name.Trim().Length <= 80)
            .WithMessage(BusinessExceptionMessages.InvalidCategoryName);
    }
}
