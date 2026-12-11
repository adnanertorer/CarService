namespace Adoroid.CarService.Application.Features.Stock.Dtos;

public sealed record StockUsageRow(Guid Id, Guid MainServiceId, string Operation, string Material, string? Plate,
    DateTime OperationDate, decimal Quantity, string Unit, decimal SaleAmount, decimal? PurchaseCost, int ServiceStatus);
