using Poseidon.Core.Abstracts.Entites.Tenancy;

namespace Adoroid.CarService.Domain.Entities;

public class SubService : TenantEntity<Guid, Guid>
{
    public Guid MainServiceId { get; set; }
    public string Operation { get; set; }
    public Guid? EmployeeId { get; set; }
    public string? CompanyRepresentativeName { get; set; }
    public DateTime OperationDate { get; set; }
    public string? Description { get; set; }
    public string? Material { get; set; }
    public string? MaterialBrand { get; set; }
    public decimal? MaterialCost { get; set; }
    public Guid? StockItemId { get; set; }
    public StockItem? StockItem { get; set; }
    public decimal? StockQuantity { get; set; }
    public string? StockUnit { get; set; }
    public string? StockUsageUnit { get; set; }
    public decimal? StockSaleUnitPrice { get; set; }
    public decimal? StockPurchaseCost { get; set; }
    public decimal? StockPurchaseUnitPrice { get; set; }
    public uint Version { get; set; }
    public Guid? SupplierId { get; set; }
    public decimal? Discount { get; set; }
    public decimal Cost { get; set; }

    public MainService MainService { get; set; }
    public Employee? Employee { get; set; }
    public Supplier? Supplier { get; set; }
}
