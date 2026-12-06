using Adoroid.CarService.Domain.Entities;
using Poseidon.Core.Contracts.Tenancy;

namespace Adoroid.CarService.Application.Features.Companies.Abstracts;

public interface ICompanyReposiyory : ITenantRepository<Company, Guid, Guid>,
    IAsyncTenantRepository<Company, Guid, Guid>
{
    Task<bool> IsCompanyExistsAsync(string taxNumber, string companyEmail, CancellationToken cancellationToken);
    Task<bool> IsCompanyExistsAsync(Guid id, CancellationToken cancellationToken);
    Task<Company?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<Company?> GetByIdAsNoTrackingAsync(Guid id, CancellationToken cancellationToken);
    IQueryable<Company> GetAllWithIncludes();
}
