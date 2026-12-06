using Adoroid.CarService.Application.Features.Companies.Abstracts;
using Adoroid.CarService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Poseidon.Core.Contracts.Auth;
using Poseidon.Core.Contracts.Tenancy;
using Poseidon.Core.Exceptions.Tenancy;
using Poseidon.Core.Repositories.Tenancy;

namespace Adoroid.CarService.Persistence.Repositories;

public class CompanyRepository(CarServiceDbContext dbContext, ICurrentUserProvider<Guid> currentUserProvider,
    ICurrentTenantProvider<Guid> currentTenantProvider) :
    TenantRepositoryBase<Company, Guid, CarServiceDbContext, Guid>
        (dbContext, currentUserProvider, currentTenantProvider, dbContext.UsesSaveChangesAudit), ICompanyReposiyory
{
    protected override void PrepareForAdd(Company entity, Guid tenantId)
    {
        ArgumentNullException.ThrowIfNull(entity);

        if (entity.Id != Guid.Empty && entity.Id != tenantId)
            throw new TenantAccessException();

        base.PrepareForAdd(entity, tenantId);
        entity.Id = tenantId;
    }

    public async Task<Company?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await Query().FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
    }

    public async Task<Company?> GetByIdAsNoTrackingAsync(Guid id, CancellationToken cancellationToken)
    {
        return await Query()
            .Include(i => i.City)
            .Include(i => i.District)
            .Include(i => i.CompanyServices).ThenInclude(i => i.MasterService)
            .AsNoTracking().FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
    }

    public async Task<bool> IsCompanyExistsAsync(string taxNumber, string companyEmail, CancellationToken cancellationToken)
    {
        return await Query().AsNoTracking()
            .AnyAsync(x => x.TaxNumber == taxNumber || x.CompanyEmail == companyEmail, cancellationToken);
    }

    public IQueryable<Company> GetAllWithIncludes()
    {
        return Query()
        .Include(i => i.City)
        .Include(i => i.District)
        .Include(i => i.CompanyServices).ThenInclude(i => i.MasterService)
        .AsNoTracking();
    }

    public async Task<bool> IsCompanyExistsAsync(Guid id, CancellationToken cancellationToken)
    {
        return await Query().AsNoTracking()
           .AnyAsync(x => x.Id == id, cancellationToken);
    }
}
