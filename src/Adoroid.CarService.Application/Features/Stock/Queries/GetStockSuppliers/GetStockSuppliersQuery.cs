using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Features.Stock.Dtos;
using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Wrappers;

namespace Adoroid.CarService.Application.Features.Stock.Queries.GetStockSuppliers;

public sealed record GetStockSuppliersQuery() : IRequest<Response<List<StockSupplierDto>>>;

public sealed class GetStockSuppliersQueryHandler(IUnitOfWork unitOfWork) : IRequestHandler<GetStockSuppliersQuery, Response<List<StockSupplierDto>>>
{
    public async Task<Response<List<StockSupplierDto>>> Handle(GetStockSuppliersQuery request, CancellationToken cancellationToken)
    {
        return Response<List<StockSupplierDto>>.Success(await unitOfWork.Stock.ListSuppliersAsync(cancellationToken));
    }
}
