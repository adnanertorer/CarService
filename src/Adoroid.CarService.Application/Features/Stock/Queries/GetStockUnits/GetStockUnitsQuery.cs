using Adoroid.CarService.Application.Features.Stock.Dtos;
using Adoroid.CarService.Domain.Entities;
using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Wrappers;

namespace Adoroid.CarService.Application.Features.Stock.Queries.GetStockUnits;

public sealed record GetStockUnitsQuery : IRequest<Response<List<StockUnitDto>>>;

public sealed class GetStockUnitsQueryHandler : IRequestHandler<GetStockUnitsQuery, Response<List<StockUnitDto>>>
{
    public Task<Response<List<StockUnitDto>>> Handle(GetStockUnitsQuery request, CancellationToken cancellationToken) =>
        Task.FromResult(Response<List<StockUnitDto>>.Success(StockUnits.Definitions.Select(unit =>
            new StockUnitDto(unit.Code, unit.Label, unit.Step,
                StockUnits.Definitions.Single(baseUnit => baseUnit.Unit == unit.BaseUnit).Code, unit.ToBaseFactor)).ToList()));
}
