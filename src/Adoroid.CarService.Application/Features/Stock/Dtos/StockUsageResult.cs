namespace Adoroid.CarService.Application.Features.Stock.Dtos;

public sealed record StockUsageResult(decimal? PurchaseCost, string? Error = null);
