using Adoroid.CarService.Application.Common.Enums;
using Adoroid.CarService.Application.Features.Vehicles.Abstracts;
using Adoroid.CarService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Poseidon.Core.Contracts.Auth;
using Poseidon.Core.Contracts.Tenancy;
using Poseidon.Core.Repositories.Tenancy;

namespace Adoroid.CarService.Persistence.Repositories;

internal class VehicleUserRepository(CarServiceDbContext dbContext, ICurrentUserProvider<Guid> currentUserProvider,
    ICurrentTenantProvider<Guid> currentTenantProvider) :
    TenantRepositoryBase<VehicleUser, Guid, CarServiceDbContext, Guid>
        (dbContext, currentUserProvider, currentTenantProvider, dbContext.UsesSaveChangesAudit), IVehicleUserRepository
{
    public IQueryable<VehicleUser> GetQueryable()
    {
        return Query()
            .AsNoTracking();
    }

    public async Task<IEnumerable<VehicleUser>> GetVehicleUsersByType(Guid vehicleId, int type, CancellationToken cancellationToken = default)
    {
        return await Query()
            .Where(i => i.VehicleId == vehicleId && i.UserTypeId == type)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> IsVehicleNotTempoary(Guid vehicleId, CancellationToken cancellationToken = default)
    {
        return await Query().AsNoTracking()
            .AnyAsync(i => i.VehicleId == vehicleId &&
                (i.UserTypeId == (int)VehicleUserTypeEnum.Master || i.UserTypeId == (int)VehicleUserTypeEnum.Driver),
            cancellationToken);
    }
}
