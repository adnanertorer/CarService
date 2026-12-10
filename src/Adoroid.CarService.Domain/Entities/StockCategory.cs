using Poseidon.Core.Abstracts.Entites.Tenancy;

namespace Adoroid.CarService.Domain.Entities;

public class StockCategory : TenantEntity<Guid, Guid>
{
    public string Name { get; set; } = "";
    public string NormalizedName { get; set; } = "";
}
