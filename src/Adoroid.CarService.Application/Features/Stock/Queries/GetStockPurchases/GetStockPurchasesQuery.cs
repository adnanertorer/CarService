using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Features.Stock.Dtos;
using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Wrappers;

namespace Adoroid.CarService.Application.Features.Stock.Queries.GetStockPurchases;

public sealed record GetStockPurchasesQuery(Guid StockItemId) : IRequest<Response<List<StockPurchaseDto>>>;

public sealed class GetStockPurchasesQueryHandler(IUnitOfWork unitOfWork) : IRequestHandler<GetStockPurchasesQuery, Response<List<StockPurchaseDto>>>
{
    public async Task<Response<List<StockPurchaseDto>>> Handle(GetStockPurchasesQuery request, CancellationToken cancellationToken)
    {
        return Response<List<StockPurchaseDto>>.Success(await unitOfWork.Stock.ListPurchasesAsync(request.StockItemId, cancellationToken));
    }
}
