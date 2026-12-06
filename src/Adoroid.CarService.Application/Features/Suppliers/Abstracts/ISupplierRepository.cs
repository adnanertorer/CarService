using Adoroid.CarService.Domain.Entities;
using System.Threading.Tasks;
using Poseidon.Core.Contracts.Tenancy;

namespace Adoroid.CarService.Application.Features.Suppliers.Abstracts;

public interface ISupplierRepository : ITenantRepository<Supplier, Guid, Guid>,
    IAsyncTenantRepository<Supplier, Guid, Guid>
{
    Task<bool> IsExist(string name, string contactName, string phoneNumber, CancellationToken cancellationToken);
    Task<Supplier?> GetByIdAsync(string id, bool asNoTracking, CancellationToken cancellationToken);
    IQueryable<Supplier> GetAll(CancellationToken cancellationToken = default);
    Task<Supplier?> GetByIdWithIncludesAsync(string id, bool asNoTracking, CancellationToken cancellationToken);
}
