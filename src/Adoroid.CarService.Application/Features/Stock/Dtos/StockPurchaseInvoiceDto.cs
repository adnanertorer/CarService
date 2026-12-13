using Adoroid.CarService.Domain.Enums;

namespace Adoroid.CarService.Application.Features.Stock.Dtos;

public sealed record StockPurchaseInvoiceDto(Guid PurchaseId, string Number, DateOnly Date, string? SupplierInvoiceNumber,
    string SupplierName, string ItemName, string Unit, decimal PackageQuantity, int PackageCount,
    decimal PackagePrice, decimal Quantity, decimal Total, decimal NetAmount, decimal VatAmount,
    StockPurchaseVatRate? VatRate, bool VatIncluded, StockPurchaseInvoicePartyDto? Supplier,
    StockPurchaseInvoicePartyDto? Buyer, int? BoxesPerCarton);
