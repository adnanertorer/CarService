using Adoroid.CarService.Domain.Entities;
using Poseidon.Core.Contracts.Tenancy;

namespace Adoroid.CarService.Application.Features.UserToCompanies.Abstracts;

public interface IUserToCompanyRepository : ITenantRepository<UserToCompany, Guid, Guid>,
    IAsyncTenantRepository<UserToCompany, Guid, Guid>
{
    Task<bool> IsExists(Guid userId, CancellationToken cancellationToken);
    Task<UserToCompany?> GetByIdAsync(Guid id, bool asNoTracking, CancellationToken cancellationToken);
    Task<UserToCompany?> GetByIdWithIncludedAsync(Guid id, bool asNoTracking, CancellationToken cancellationToken);
    IQueryable<UserToCompany> GetQueryable();
}
