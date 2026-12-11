using Adoroid.CarService.Application.Features.CashAccounts.ExceptionMessages;
using FluentValidation;

namespace Adoroid.CarService.Application.Features.CashAccounts.Commands.DepositToCash.Validators;

public sealed class DepositToCashAccountCommandValidator : AbstractValidator<DepositToCashAccountCommand>
{
    public DepositToCashAccountCommandValidator()
    {
        RuleFor(request => request.CashAccountId).NotEmpty().WithMessage(BusinessExceptionMessages.PleaseSelectAValidCashAccount);
        RuleFor(request => request.RequestId).NotEmpty().WithMessage(BusinessExceptionMessages.PleaseSelectAValidCashAccount);
        RuleFor(request => request.Amount).Must(amount =>
                amount > 0 && amount <= 9_999_999_999_999_999.99m && decimal.Round(amount, 2) == amount)
            .WithMessage(BusinessExceptionMessages.AmountMustBeGreaterThanZeroAndHaveAtMostTwoDecimalPlaces);
        RuleFor(request => request.Description).Must(note => !string.IsNullOrWhiteSpace(note) && note.Trim().Length <= 500)
            .WithMessage(BusinessExceptionMessages.DescriptionMustBeBetweenOneAndFiveHundredCharacters);
    }
}
