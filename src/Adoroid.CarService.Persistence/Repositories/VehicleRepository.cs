using Adoroid.CarService.Application.Features.Vehicles.Abstracts;
using Adoroid.CarService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Poseidon.Core.Contracts.Auth;
using Poseidon.Core.Contracts.Tenancy;
using Poseidon.Core.Repositories.Tenancy;

namespace Adoroid.CarService.Persistence.Repositories;

public class VehicleRepository(CarServiceDbContext dbContext, ICurrentUserProvider<Guid> currentUserProvider,
    ICurrentTenantProvider<Guid> currentTenantProvider) :
    TenantRepositoryBase<Vehicle, Guid, CarServiceDbContext, Guid>
        (dbContext, currentUserProvider, currentTenantProvider, dbContext.UsesSaveChangesAudit), IVehicleRepository
{
    public async Task<bool> ExistsAsync(string plate, string serialNumber, CancellationToken cancellationToken = default)
    {
       return await Query()
            .AsNoTracking()
            .AnyAsync(i => i.Plate == plate && i.SerialNumber == serialNumber, cancellationToken);
    }

    public IQueryable<Vehicle> GetAll(Guid userId, CancellationToken cancellationToken = default)
    {
        var query = from cus in Context.Customers
                    from vu in Context.VehicleUsers
                    where (cus.Id == vu.UserId || cus.MobileUserId == vu.UserId)
                    join veh in Query() on vu.VehicleId equals veh.Id into vehJoin
                    from veh in vehJoin.DefaultIfEmpty()
                    select veh;

        return query;
    }

    public IQueryable<Vehicle> GetQueryable()
    {
        return Query()
            .AsNoTracking();
    }

    public async Task<Vehicle?> GetByIdAsync(Guid id, bool asNoTracking = true, CancellationToken cancellationToken = default)
    {
        var query = BuildQuery(include: null, withDeleted: false, enableTracking: !asNoTracking);

        return await query
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
    }

    public async Task<Vehicle?> GetByIdWithMainServiceAsync(Guid id, bool asNoTracking = true, CancellationToken cancellationToken = default)
    {
       var query = BuildQuery(include: null, withDeleted: false, enableTracking: !asNoTracking);

        return await query
            .Include(i => i.MainServices)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
    }

    public async Task<Vehicle?> GetByIdWithVehicleUsersAsync(Guid id, bool asNoTracking = true, CancellationToken cancellationToken = default)
    {
        var query = BuildQuery(include: null, withDeleted: false, enableTracking: !asNoTracking);

        return await query
            .Include(i => i.VehicleUsers)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
    }

    public async Task<Vehicle?> GetBySerialNumber(string plate, string serialNumber, CancellationToken cancellationToken = default)
    {
        return await Query()
             .AsNoTracking()
             .FirstOrDefaultAsync(i => i.Plate == plate && i.SerialNumber == serialNumber, cancellationToken);
    }

    public IQueryable<Vehicle> GetVehiclesByUserIdAsync(Guid userId)
    {
        return Query()
           .Include(i => i.MainServices).ThenInclude(i => i.SubServices)
           .Include(i => i.MainServices).ThenInclude(i => i.Company)
           .Where(i => i.VehicleUsers.Any(i => i.UserId == userId))
           .AsNoTracking();
    }
}
