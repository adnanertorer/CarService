using Adoroid.CarService.Application.Common.Reporting;
using Adoroid.CarService.Application.Features.Stock.ExceptionMessages;
using FluentValidation;

namespace Adoroid.CarService.Application.Features.Stock.Queries.GetStockItems.Validators;

public sealed class GetStockItemsQueryValidator : AbstractValidator<GetStockItemsQuery>
{
    public GetStockItemsQueryValidator()
    {
        RuleFor(request => request.Page).InclusiveBetween(1, ReportingPeriod.MaxPage)
            .WithMessage(BusinessExceptionMessages.InvalidFilters);
        RuleFor(request => request.Search).MaximumLength(150).WithMessage(BusinessExceptionMessages.InvalidFilters);
    }
}
