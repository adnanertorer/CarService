using Adoroid.CarService.Application.Common.ValidationMessages;
using FluentValidation;

namespace Adoroid.CarService.Application.Features.Bookings.Qeries.GetTenantBookings.Validators;

public class GetTenantBookingsQueryValidator : AbstractValidator<GetTenantBookingsQuery>
{
    public GetTenantBookingsQueryValidator()
    {
        RuleFor(i => i.PageRequest).NotNull()
           .WithMessage(ValidationMessages.PageRequestRequired);

        RuleFor(i => i.PageRequest.PageSize)
            .GreaterThan(0)
            .WithMessage(ValidationMessages.PageRequestPageSizeMustBeGreaterThanZero)
            .LessThan(100)
            .WithMessage(ValidationMessages.PageRequestPageSizeMustBeLessThan100);
    }
}
