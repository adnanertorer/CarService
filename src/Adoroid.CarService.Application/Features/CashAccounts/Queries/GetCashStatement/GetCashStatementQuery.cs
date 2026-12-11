using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Reporting;
using Adoroid.CarService.Application.Features.CashAccounts.Dtos;
using Adoroid.CarService.Application.Features.CashAccounts.ExceptionMessages;
using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Wrappers;

namespace Adoroid.CarService.Application.Features.CashAccounts.Queries.GetCashStatement;

public sealed record GetCashStatementQuery(Guid? AccountId, DateOnly? From, DateOnly? To, int Page) : IRequest<Response<CashStatement>>;

public sealed class GetCashStatementQueryHandler(IUnitOfWork unitOfWork) : IRequestHandler<GetCashStatementQuery, Response<CashStatement>>
{
    public async Task<Response<CashStatement>> Handle(GetCashStatementQuery request, CancellationToken cancellationToken)
    {
        var statement = await unitOfWork.CashAccounts.ReadStatementAsync(request.AccountId,
            ReportingPeriod.StartOfDay(request.From), ReportingPeriod.StartOfDay(request.To?.AddDays(1)), request.Page, cancellationToken);
        return statement is null
            ? Response<CashStatement>.Fail(BusinessExceptionMessages.CashAccountNotFound, statusCode: 404)
            : Response<CashStatement>.Success(statement);
    }
}
