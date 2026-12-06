using Adoroid.CarService.Domain.Entities;
using Poseidon.Core.Contracts.Tenancy;

namespace Adoroid.CarService.Application.Features.MasterServices.Abstracts;

public interface IMasterServiceRepository : ITenantRepository<MasterService, Guid, Guid>,
    IAsyncTenantRepository<MasterService, Guid, Guid>
{
    Task<MasterService?> GetByIdAsync(Guid id, bool asNoTracking, CancellationToken cancellationToken = default);
    Task<bool> ExistsByNameAsync(string name, CancellationToken cancellationToken = default);
    Task<IEnumerable<MasterService>> GetAllAsync(CancellationToken cancellationToken = default);
    IQueryable<MasterService> GetQueryable();
}
