using Adoroid.CarService.Domain.Enums;
using Poseidon.Core.Abstracts.Entites.Tenancy;

namespace Adoroid.CarService.Domain.Entities;

public class StockPurchase : TenantEntity<Guid, Guid>
{
    public Guid StockItemId { get; set; }
    public StockItem StockItem { get; set; } = null!;
    public Guid SupplierId { get; set; }
    public Supplier Supplier { get; set; } = null!;
    public string Unit { get; set; } = "litre";
    public decimal PackageLitres { get; set; }
    public int PackageCount { get; set; }
    public int? BoxesPerCarton { get; set; }
    public decimal PackagePrice { get; set; }
    public decimal? SaleUnitPrice { get; set; }
    public decimal RemainingLitres { get; set; }
    public bool OpeningBalance { get; set; }
    public DateOnly? InvoiceDate { get; set; }
    public string? SupplierInvoiceNumber { get; set; }
    public string? InvoiceSupplierName { get; set; }
    public string? InvoiceItemName { get; set; }
    public StockPurchaseVatRate? VatRate { get; set; }
    public bool VatIncluded { get; set; }
    public decimal VatAmount { get; set; }

    public decimal EnteredAmount => PackagePrice * (PackageCount / (BoxesPerCarton ?? 1));
    public decimal NetAmount => EnteredAmount - (VatIncluded ? VatAmount : 0);
    public decimal TotalAmount => EnteredAmount + (VatIncluded ? 0 : VatAmount);

    public static decimal CalculateVatAmount(decimal enteredAmount, StockPurchaseVatRate? rate, bool included)
    {
        if (rate is null)
            return 0;

        var percentage = (int)rate.Value / 100m;
        return included
            ? enteredAmount - decimal.Round(enteredAmount / (1 + percentage), 2, MidpointRounding.AwayFromZero)
            : decimal.Round(enteredAmount * percentage, 2, MidpointRounding.AwayFromZero);
    }
}
