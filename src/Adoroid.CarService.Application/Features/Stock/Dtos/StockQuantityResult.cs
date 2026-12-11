namespace Adoroid.CarService.Application.Features.Stock.Dtos;

public sealed record StockQuantityResult(decimal? PurchaseUnitPrice, string? Error = null);
