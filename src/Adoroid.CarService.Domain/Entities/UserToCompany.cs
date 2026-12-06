using Poseidon.Core.Abstracts.Entites.Tenancy;

namespace Adoroid.CarService.Domain.Entities;

public class UserToCompany : TenantEntity<Guid, Guid>
{
    public Guid UserId { get; set; }
    public Guid CompanyId { get; set; } 
    public int UserType { get; set; } 
    public User User { get; set; } 
    public Company Company { get; set; } 
}
