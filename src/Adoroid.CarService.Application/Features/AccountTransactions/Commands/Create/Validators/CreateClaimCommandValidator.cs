using Adoroid.CarService.Application.Common.ValidationMessages;
using FluentValidation;
using Adoroid.CarService.Application.Features.AccountTransactions.ExceptionMessages;
using Adoroid.CarService.Domain.Enums;

namespace Adoroid.CarService.Application.Features.AccountTransactions.Commands.Create.Validators;

public class CreateClaimCommandValidator : AbstractValidator<CreateClaimCommand>
{
    public CreateClaimCommandValidator()
    {
        RuleFor(x => x.AccountOwnerType).Must(type => type is AccountOwnerTypeEnum.Customer or AccountOwnerTypeEnum.MobileUser)
            .WithMessage(BusinessExceptionMessages.InvalidClaimOwner);

        RuleFor(x => x.CustomerId)
           .NotNull()
           .WithMessage(string.Format(ValidationMessages.Required, "Müşteri Id"));

        RuleFor(x => x.TransactionDate)
          .NotNull()
          .WithMessage(string.Format(ValidationMessages.Required, "İşlem Tarihi"));

        RuleFor(x => x.Claim)
         .NotNull()
         .WithMessage(string.Format(ValidationMessages.Required, "Miktar"))
         .GreaterThan(0)
         .WithMessage(string.Format(ValidationMessages.Required, "Miktar"));
    }
}
