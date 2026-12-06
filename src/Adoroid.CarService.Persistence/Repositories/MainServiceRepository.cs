using Adoroid.CarService.Application.Features.MainServices.Abstracts;
using Adoroid.CarService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Poseidon.Core.Contracts.Auth;
using Poseidon.Core.Contracts.Tenancy;
using Poseidon.Core.Repositories.Tenancy;

namespace Adoroid.CarService.Persistence.Repositories;

public class MainServiceRepository(CarServiceDbContext dbContext, ICurrentUserProvider<Guid> currentUserProvider,
    ICurrentTenantProvider<Guid> currentTenantProvider) :
    TenantRepositoryBase<MainService, Guid, CarServiceDbContext, Guid>
        (dbContext, currentUserProvider, currentTenantProvider, dbContext.UsesSaveChangesAudit), IMainServiceRepository
{
    public IQueryable<MainService> GetWithVehicle(bool asNoTracking = true)
    {
        var query = Query()
             .Include(i => i.Vehicle)
                 .ThenInclude(v => v.VehicleUsers)
             .Where(i => i.Vehicle != null);

        return asNoTracking ? query.AsNoTracking() : query;
    }

    public async Task<MainService?> GetByIdAsync(Guid id, bool asNoTracking = true, CancellationToken cancellationToken = default)
    {
        var query = BuildQuery(include: null, withDeleted: false, enableTracking: !asNoTracking);

        return await query
            .Include(i => i.Vehicle)
            .FirstOrDefaultAsync(predicate: c => c.Id == id, cancellationToken);
    }

    public async Task<MainService?> GetByIdWithVehiclesAsync(Guid id, bool asNoTracking = true, CancellationToken cancellationToken = default)
    {
        return await GetAsync(i => i.Id == id,
            include: query => query.Include(i => i.Vehicle).ThenInclude(v => v!.VehicleUsers),
            enableTracking: !asNoTracking, cancellationToken: cancellationToken);
    }

    public IQueryable<MainService> GetByVehicleIdWithUser(Guid vehicleId, Guid userId, bool asNoTracking = true)
    {
        var query = Query()
            .Include(i => i.Vehicle)
            .ThenInclude(v => v!.VehicleUsers)
            .Where(i => i.VehicleId == vehicleId &&
                        i.Vehicle!.VehicleUsers.Any(vu => vu.UserId == userId));

        return asNoTracking ? query.AsNoTracking() : query;
    }
}
