using Adoroid.CarService.Application.Features.Suppliers.Abstracts;
using Adoroid.CarService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Poseidon.Core.Contracts.Auth;
using Poseidon.Core.Contracts.Tenancy;
using Poseidon.Core.Repositories.Tenancy;

namespace Adoroid.CarService.Persistence.Repositories;

public class SupplierRepository(CarServiceDbContext dbContext, ICurrentUserProvider<Guid> currentUserProvider,
    ICurrentTenantProvider<Guid> currentTenantProvider) :
    TenantRepositoryBase<Supplier, Guid, CarServiceDbContext, Guid>
        (dbContext, currentUserProvider, currentTenantProvider, dbContext.UsesSaveChangesAudit), ISupplierRepository
{
    public IQueryable<Supplier> GetAll(CancellationToken cancellationToken = default)
    {
        return Query()
            .Include(i => i.City)
            .Include(i => i.District)
            .AsNoTracking();
    }

    public Task<Supplier?> GetByIdAsync(string id, bool asNoTracking, CancellationToken cancellationToken)
    {
         var query = BuildQuery(include: null, withDeleted: false, enableTracking: !asNoTracking);

        return query.FirstOrDefaultAsync(i => i.Id.ToString() == id, cancellationToken);
    }

    public Task<Supplier?> GetByIdWithIncludesAsync(string id, bool asNoTracking, CancellationToken cancellationToken)
    {
        return GetAsync(i => i.Id.ToString() == id,
            include: query => query.Include(i => i.City).Include(i => i.District),
            enableTracking: !asNoTracking, cancellationToken: cancellationToken);
    }

    public async Task<bool> IsExist(string name, string contactName, string phoneNumber, CancellationToken cancellationToken)
    {
        return await Query()
             .AsNoTracking()
             .AnyAsync(i => i.Name == name || i.ContactName == contactName || i.PhoneNumber == phoneNumber, cancellationToken);
    }
}
