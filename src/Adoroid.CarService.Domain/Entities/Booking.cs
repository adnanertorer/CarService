using Poseidon.Core.Abstracts.Entites.Tenancy;

namespace Adoroid.CarService.Domain.Entities;

public class Booking :  TenantEntity<Guid, Guid>
{
    public Guid MobileUserId { get; set; }
    public Guid CompanyId { get; set; }
    public DateTime BookingDate { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string VehicleBrand { get; set; } = string.Empty;
    public string VehicleModel { get; set; } = string.Empty;
    public int VehicleYear { get; set; }
    public int Status { get; set; }
    public string? CompanyMessage { get; set; }

    public MobileUser MobileUser { get; set; }
    public Company Company { get; set; }
}
