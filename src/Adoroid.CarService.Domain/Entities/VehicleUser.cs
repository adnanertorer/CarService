using Poseidon.Core.Abstracts.Entites.Tenancy;

namespace Adoroid.CarService.Domain.Entities;

public class VehicleUser : TenantEntity<Guid, Guid>
{
    public Guid VehicleId { get; set; }
    public Guid UserId { get; set; }
    public int UserTypeId { get; set; }
    public Guid? CustomerId { get; set; } // sadece EF'nin shadow property üretmemesi için tanımlandı, kullanılmaz!

    public Vehicle Vehicle { get; set; }
    public Customer? Customer {  get; set; }
}
