using Adoroid.CarService.Application.Features.CompanyMasterServices.Abstracts;
using Adoroid.CarService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Poseidon.Core.Contracts.Auth;
using Poseidon.Core.Contracts.Tenancy;
using Poseidon.Core.Repositories.Tenancy;

namespace Adoroid.CarService.Persistence.Repositories;

public class CompanyServiceRepository(CarServiceDbContext dbContext, ICurrentUserProvider<Guid> currentUserProvider,
    ICurrentTenantProvider<Guid> currentTenantProvider) :
    TenantRepositoryBase<CompanyService, Guid, CarServiceDbContext, Guid>
    (dbContext, currentUserProvider, currentTenantProvider, dbContext.UsesSaveChangesAudit), ICompanyServiceRepository
{
    public async Task<CompanyService?> GetById(Guid id, bool asNoTracking, CancellationToken cancellationToken = default)
    {
        return await GetAsync(i => i.Id == id, enableTracking: !asNoTracking, cancellationToken: cancellationToken);
    }

    public async Task<CompanyService?> GetByIdWithSubTables(Guid id, bool asNoTracking, CancellationToken cancellationToken = default)
    {
        return await BuildQuery(i => i.Include(i => i.MasterService).Include(i => i.Company), enableTracking: !asNoTracking, withDeleted: false)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
    }

    public IQueryable<CompanyService> GetMasterServices(CancellationToken cancellationToken = default)
    {
        return BuildQuery(i => i.Include(i => i.MasterService).Include(i => i.Company), enableTracking: false, withDeleted: false);
    }

    public async Task<bool> IsExistAsync(Guid masterServiceId, CancellationToken cancellationToken = default)
    {
        return await AnyAsync(i => i.MasterServiceId == masterServiceId, enableTracking: false, cancellationToken: cancellationToken);
    }
}
