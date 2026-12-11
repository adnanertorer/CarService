namespace Adoroid.CarService.Application.Features.Stock.Dtos;

public sealed record StockItemDto(Guid Id, Guid CategoryId, string Name, string? Code, string? Brand, string Unit,
    decimal Quantity, uint Version, Guid? SupplierId, string? SupplierName, decimal? PurchaseUnitPrice,
    bool IsSellable, decimal? SaleUnitPrice, bool TracksPackages);
