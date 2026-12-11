using Adoroid.CarService.Application.Features.CashAccounts.ExceptionMessages;
using FluentValidation;

namespace Adoroid.CarService.Application.Features.CashAccounts.Commands.Create.Validators;

public sealed class CreateCashAccountCommandValidator : AbstractValidator<CreateCashAccountCommand>
{
    public CreateCashAccountCommandValidator()
    {
        RuleFor(request => request.Name).Must(name => !string.IsNullOrWhiteSpace(name) && name.Trim().Length <= 100)
            .WithMessage(BusinessExceptionMessages.One_To_Hundred_Character_Name_And_Valid_Type);
        RuleFor(request => request.Type).IsInEnum()
            .WithMessage(BusinessExceptionMessages.One_To_Hundred_Character_Name_And_Valid_Type);
    }
}
