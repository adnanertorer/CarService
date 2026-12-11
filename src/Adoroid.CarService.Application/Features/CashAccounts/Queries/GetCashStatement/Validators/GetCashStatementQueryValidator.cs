using Adoroid.CarService.Application.Common.Reporting;
using Adoroid.CarService.Application.Features.CashAccounts.ExceptionMessages;
using FluentValidation;

namespace Adoroid.CarService.Application.Features.CashAccounts.Queries.GetCashStatement.Validators;

public sealed class GetCashStatementQueryValidator : AbstractValidator<GetCashStatementQuery>
{
    public GetCashStatementQueryValidator()
    {
        RuleFor(request => request).Must(request => ReportingPeriod.IsValid(request.From, request.To, request.Page))
            .WithMessage(BusinessExceptionMessages.InvalidReportingPeriod);
    }
}
