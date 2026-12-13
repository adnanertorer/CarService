using Adoroid.CarService.Domain.Enums;

namespace Adoroid.CarService.Application.Features.Stock.Dtos;

public sealed record StockPurchaseInput(Guid RequestId, Guid SupplierId, decimal PackageLitres, int PackageCount, decimal PackagePrice,
    Guid CashAccountId, string? Description, DateOnly? InvoiceDate = null, string? SupplierInvoiceNumber = null,
    StockPurchaseVatRate? VatRate = null, bool VatIncluded = false, decimal? VatAmount = null,
    decimal? SaleUnitPrice = null, Guid? OpeningStockSupplierId = null, decimal? OpeningStockUnitPrice = null,
    int? BoxesPerCarton = null)
{
    public decimal EnteredAmount => PackagePrice * (PackageCount / Math.Max(BoxesPerCarton ?? 1, 1));
}
