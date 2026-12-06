using Poseidon.Core.Abstracts.Entites.Tenancy;

namespace Adoroid.CarService.Domain.Entities;

public class CompanyService : TenantEntity<Guid, Guid>
{
    public Guid CompanyId { get; set; }
    public Guid MasterServiceId { get; set; }

    public Company Company { get; set; }
    public MasterService MasterService { get; set; }
}
