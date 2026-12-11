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
    public decimal PackagePrice { get; set; }
    public decimal RemainingLitres { get; set; }
    public bool OpeningBalance { get; set; }
    public DateOnly? InvoiceDate { get; set; }
    public string? SupplierInvoiceNumber { get; set; }
    public string? InvoiceSupplierName { get; set; }
    public string? InvoiceItemName { get; set; }
}
