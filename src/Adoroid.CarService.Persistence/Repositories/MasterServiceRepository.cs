using Adoroid.CarService.Application.Features.MasterServices.Abstracts;
using Adoroid.CarService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Poseidon.Core.Contracts.Auth;
using Poseidon.Core.Contracts.Tenancy;
using Poseidon.Core.Repositories.Tenancy;

namespace Adoroid.CarService.Persistence.Repositories;

public class MasterServiceRepository(CarServiceDbContext dbContext, ICurrentUserProvider<Guid> currentUserProvider,
    ICurrentTenantProvider<Guid> currentTenantProvider) :
    TenantRepositoryBase<MasterService, Guid, CarServiceDbContext, Guid>
        (dbContext, currentUserProvider, currentTenantProvider, dbContext.UsesSaveChangesAudit), IMasterServiceRepository
{
    public async Task<bool> ExistsByNameAsync(string name, CancellationToken cancellationToken = default)
    {
       return await Query()
            .AsNoTracking()
            .AnyAsync(x => x.ServiceName == name, cancellationToken);
    }

    public async Task<IEnumerable<MasterService>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await Query()
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<MasterService?> GetByIdAsync(Guid id, bool asNoTracking, CancellationToken cancellationToken = default)
    {
       var query = BuildQuery(include: null, withDeleted: false, enableTracking: !asNoTracking);

        return await query.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public IQueryable<MasterService> GetQueryable()
    {
        return Query().AsNoTracking().AsQueryable();
    }
}
