using Adoroid.CarService.Domain.Entities;
using Poseidon.Core.Contracts.Tenancy;

namespace Adoroid.CarService.Application.Features.Vehicles.Abstracts;

public interface IVehicleUserRepository : ITenantRepository<VehicleUser, Guid, Guid>,
    IAsyncTenantRepository<VehicleUser, Guid, Guid>
{
    IQueryable<VehicleUser> GetQueryable();
    Task<IEnumerable<VehicleUser>> GetVehicleUsersByType(Guid vehicleId, int type, CancellationToken cancellationToken = default);
    Task<bool> IsVehicleNotTempoary(Guid vehicleId, CancellationToken cancellationToken = default);
}
