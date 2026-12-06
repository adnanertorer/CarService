using Adoroid.CarService.Application.Features.UserToCompanies.Abstracts;
using Adoroid.CarService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Poseidon.Core.Contracts.Auth;
using Poseidon.Core.Contracts.Tenancy;
using Poseidon.Core.Repositories.Tenancy;

namespace Adoroid.CarService.Persistence.Repositories;

public class UserToCompanyRepository(CarServiceDbContext dbContext, ICurrentUserProvider<Guid> currentUserProvider,
    ICurrentTenantProvider<Guid> currentTenantProvider) :
    TenantRepositoryBase<UserToCompany, Guid, CarServiceDbContext, Guid>
        (dbContext, currentUserProvider, currentTenantProvider, dbContext.UsesSaveChangesAudit), IUserToCompanyRepository
{
    public async Task<UserToCompany?> GetByIdAsync(Guid id, bool asNoTracking, CancellationToken cancellationToken)
    {
        return await GetAsync(i => i.Id == id, enableTracking: !asNoTracking, cancellationToken: cancellationToken);
    }

    public async Task<UserToCompany?> GetByIdWithIncludedAsync(Guid id, bool asNoTracking, CancellationToken cancellationToken)
    {
        return await GetAsync(i => i.Id == id,
            include: query => query.Include(i => i.Company).Include(i => i.User),
            enableTracking: !asNoTracking, cancellationToken: cancellationToken);
    }

    public IQueryable<UserToCompany> GetQueryable()
    {
        return Query()
            .Include(i => i.Company)
            .Include(i => i.User)
            .AsNoTracking();
    }

    public async Task<bool> IsExists(Guid userId, CancellationToken cancellationToken)
    {
        return await Query()
            .AsNoTracking()
            .AnyAsync(i => i.UserId == userId, cancellationToken);
    }
}
