using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Features.Stock.Dtos;
using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Wrappers;

namespace Adoroid.CarService.Application.Features.Stock.Queries.GetStockCategories;

public sealed record GetStockCategoriesQuery() : IRequest<Response<List<StockCategoryDto>>>;

public sealed class GetStockCategoriesQueryHandler(IUnitOfWork unitOfWork) : IRequestHandler<GetStockCategoriesQuery, Response<List<StockCategoryDto>>>
{
    public async Task<Response<List<StockCategoryDto>>> Handle(GetStockCategoriesQuery request, CancellationToken cancellationToken)
    {
        return Response<List<StockCategoryDto>>.Success(await unitOfWork.Stock.ListCategoriesAsync(cancellationToken));
    }
}
