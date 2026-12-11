using Poseidon.Core.Abstracts.Entites.Tenancy;

namespace Adoroid.CarService.Domain.Entities;

public class StockConsumption : TenantEntity<Guid, Guid>
{
    public Guid SubServiceId { get; set; }
    public SubService SubService { get; set; } = null!;
    public Guid StockPurchaseId { get; set; }
    public StockPurchase StockPurchase { get; set; } = null!;
    public decimal Litres { get; set; }
    public int Sequence { get; set; }
}
