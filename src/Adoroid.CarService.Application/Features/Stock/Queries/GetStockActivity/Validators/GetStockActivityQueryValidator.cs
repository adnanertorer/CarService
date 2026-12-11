using Adoroid.CarService.Application.Common.Reporting;
using Adoroid.CarService.Application.Features.Stock.ExceptionMessages;
using FluentValidation;

namespace Adoroid.CarService.Application.Features.Stock.Queries.GetStockActivity.Validators;

public sealed class GetStockActivityQueryValidator : AbstractValidator<GetStockActivityQuery>
{
    public GetStockActivityQueryValidator()
    {
        RuleFor(request => request).Must(request => ReportingPeriod.IsValid(request.From, request.To, request.Page))
            .WithMessage(BusinessExceptionMessages.InvalidReportingPeriod);
    }
}
