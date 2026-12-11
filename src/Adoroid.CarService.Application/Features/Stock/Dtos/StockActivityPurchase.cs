namespace Adoroid.CarService.Application.Features.Stock.Dtos;

public sealed record StockActivityPurchase(Guid Id, string Material, string Unit, DateTimeOffset ReceivedAt,
    decimal Quantity, decimal PurchaseAmount, decimal? PaidAmount, string? SupplierName, string? CashAccountName);
