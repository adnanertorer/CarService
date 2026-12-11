using Adoroid.CarService.Domain.Enums;
using Poseidon.Core.Abstracts.Entites.Tenancy;

namespace Adoroid.CarService.Domain.Entities;

public class CashAccount : TenantEntity<Guid, Guid>
{
    public string Name { get; set; } = "";
    public string NormalizedName { get; set; } = "";
    public CashAccountType Type { get; set; }
    public ICollection<CashEntry> Entries { get; } = new List<CashEntry>();
}
