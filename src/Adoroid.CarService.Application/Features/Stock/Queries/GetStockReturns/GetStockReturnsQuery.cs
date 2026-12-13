using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Features.Stock.Dtos;
using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Wrappers;

namespace Adoroid.CarService.Application.Features.Stock.Queries.GetStockReturns;

public sealed record GetStockReturnsQuery(Guid PurchaseId) : IRequest<Response<List<StockReturnDto>>>;

public sealed class GetStockReturnsQueryHandler(IUnitOfWork unitOfWork) : IRequestHandler<GetStockReturnsQuery, Response<List<StockReturnDto>>>
{
    public async Task<Response<List<StockReturnDto>>> Handle(GetStockReturnsQuery request, CancellationToken ct) =>
        Response<List<StockReturnDto>>.Success(await unitOfWork.Stock.ListReturnsAsync(request.PurchaseId, ct));
}
