using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Features.Stock.Dtos;
using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Wrappers;

namespace Adoroid.CarService.Application.Features.Stock.Queries.GetStockItems;

public sealed record GetStockItemsQuery(Guid? CategoryId, string? Search, int Page, bool SellableOnly) : IRequest<Response<StockPage>>;

public sealed class GetStockItemsQueryHandler(IUnitOfWork unitOfWork) : IRequestHandler<GetStockItemsQuery, Response<StockPage>>
{
    public async Task<Response<StockPage>> Handle(GetStockItemsQuery request, CancellationToken cancellationToken)
    {
        var page = await unitOfWork.Stock.ListItemsAsync(request.CategoryId, request.Search?.Trim(), request.Page,
            cancellationToken, request.SellableOnly);
        return Response<StockPage>.Success(page);
    }
}
