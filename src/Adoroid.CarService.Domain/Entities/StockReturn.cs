using Poseidon.Core.Abstracts.Entites.Tenancy;

namespace Adoroid.CarService.Domain.Entities;

public class StockReturn : TenantEntity<Guid, Guid>
{
    public Guid StockPurchaseId { get; set; }
    public StockPurchase StockPurchase { get; set; } = null!;
    public decimal Quantity { get; set; }
    public DateOnly InvoiceDate { get; set; }
    public decimal NetAmount { get; set; }
    public decimal VatAmount { get; set; }
    public string? Note { get; set; }
}
