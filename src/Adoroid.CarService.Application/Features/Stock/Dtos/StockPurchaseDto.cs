namespace Adoroid.CarService.Application.Features.Stock.Dtos;

public sealed record StockPurchaseDto(Guid Id, string? SupplierName, decimal PackageLitres, int PackageCount,
    decimal PackagePrice, decimal RemainingLitres, bool OpeningBalance, DateTimeOffset ReceivedAt,
    string Unit, string? CashAccountName, decimal? PaidAmount, decimal TotalAmount, decimal? SaleUnitPrice, int? BoxesPerCarton);
