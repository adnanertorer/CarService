namespace Adoroid.CarService.Application.Features.Stock.Dtos;

public sealed record StockItemInput(Guid CategoryId, string? Name, string? Code, string? Brand, string? Unit,
    decimal? Quantity, uint? Version, Guid? SupplierId = null, decimal? PurchaseUnitPrice = null,
    bool IsSellable = false, decimal? SaleUnitPrice = null);
