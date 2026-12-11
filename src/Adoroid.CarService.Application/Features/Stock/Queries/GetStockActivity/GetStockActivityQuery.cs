using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Reporting;
using Adoroid.CarService.Application.Features.Stock.Dtos;
using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Wrappers;

namespace Adoroid.CarService.Application.Features.Stock.Queries.GetStockActivity;

public sealed record GetStockActivityQuery(DateOnly? From, DateOnly? To, int Page) : IRequest<Response<StockActivityReport>>;

public sealed class GetStockActivityQueryHandler(IUnitOfWork unitOfWork) : IRequestHandler<GetStockActivityQuery, Response<StockActivityReport>>
{
    public async Task<Response<StockActivityReport>> Handle(GetStockActivityQuery request, CancellationToken cancellationToken)
    {
        var report = await unitOfWork.Stock.GetActivityAsync(ReportingPeriod.StartOfDay(request.From),
            ReportingPeriod.StartOfDay(request.To?.AddDays(1)), request.Page, cancellationToken);
        return Response<StockActivityReport>.Success(report);
    }
}
