using Adoroid.CarService.Domain.Entities;
using Poseidon.Core.Contracts.Tenancy;

namespace Adoroid.CarService.Application.Features.CompanyMasterServices.Abstracts;

public interface ICompanyServiceRepository : ITenantRepository<CompanyService, Guid, Guid>,
    IAsyncTenantRepository<CompanyService, Guid, Guid>
{
    Task<bool> IsExistAsync(Guid masterServiceId, CancellationToken cancellationToken = default);
    Task<CompanyService?> GetById(Guid id, bool asNoTracking, CancellationToken cancellationToken = default);
    Task<CompanyService?> GetByIdWithSubTables(Guid id, bool asNoTracking, CancellationToken cancellationToken = default);
    IQueryable<CompanyService> GetMasterServices(CancellationToken cancellationToken = default);
}
