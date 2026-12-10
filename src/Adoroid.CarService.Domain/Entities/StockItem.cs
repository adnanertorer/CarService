using Poseidon.Core.Abstracts.Entites.Tenancy;

namespace Adoroid.CarService.Domain.Entities;

public class StockItem : TenantEntity<Guid, Guid>
{
    public Guid CategoryId { get; set; }
    public StockCategory Category { get; set; } = null!;
    public string Name { get; set; } = "";
    public string? Code { get; set; }
    public string? Brand { get; set; }
    public string Unit { get; set; } = "";
    public decimal Quantity { get; set; }
    public bool TracksPackages { get; set; }
    public Guid? SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    public decimal? PurchaseUnitPrice { get; set; }
    public bool IsSellable { get; set; }
    public decimal? SaleUnitPrice { get; set; }
    public uint Version { get; set; }
}
