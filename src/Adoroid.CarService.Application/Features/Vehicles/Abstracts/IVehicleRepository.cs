using Adoroid.CarService.Domain.Entities;
using Poseidon.Core.Contracts.Tenancy;

namespace Adoroid.CarService.Application.Features.Vehicles.Abstracts;

public interface IVehicleRepository : ITenantRepository<Vehicle, Guid, Guid>,
    IAsyncTenantRepository<Vehicle, Guid, Guid>
{
    Task<bool> ExistsAsync(string plate, string serialNumber, CancellationToken cancellationToken = default);
    Task<Vehicle?> GetByIdWithMainServiceAsync(Guid id, bool asNoTracking = true, 
        CancellationToken cancellationToken = default);
    Task<Vehicle?> GetByIdAsync(Guid id, bool asNoTracking = true, 
        CancellationToken cancellationToken = default);
    Task<Vehicle?> GetByIdWithVehicleUsersAsync(Guid id, bool asNoTracking = true,
        CancellationToken cancellationToken = default);
    Task<Vehicle?> GetBySerialNumber(string plate, string serialNumber, CancellationToken cancellationToken = default);
    IQueryable<Vehicle> GetAll(Guid userId,
        CancellationToken cancellationToken = default);
    IQueryable<Vehicle> GetQueryable();
    IQueryable<Vehicle> GetVehiclesByUserIdAsync(Guid userId);
}
