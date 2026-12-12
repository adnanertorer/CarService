using Poseidon.Core.Abstracts.Entites.Tenancy;

namespace Adoroid.CarService.Domain.Entities;

public class MainService : TenantEntity<Guid, Guid>
{
    public MainService()
    {
        SubServices = new HashSet<SubService>();
    }
    public Guid VehicleId { get; set; }
    public DateTime ServiceDate { get; set; }
    public string? Description { get; set; }
    public decimal? MaterialCost { get; set; }
    public decimal Cost { get; set; }
    public ServiceInvoice? Invoice { get; set; }
    public int ServiceStatus { get; set; }
    public decimal? Kilometers { get; set; }
    public uint Version { get; set; }

    public Vehicle? Vehicle { get; set; }
    public Company? Company { get; set; }
    public ICollection<SubService>? SubServices { get; set; }
}
