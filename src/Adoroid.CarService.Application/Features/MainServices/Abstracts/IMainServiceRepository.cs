using Adoroid.CarService.Domain.Entities;
using Poseidon.Core.Contracts.Tenancy;

namespace Adoroid.CarService.Application.Features.MainServices.Abstracts;

public interface IMainServiceRepository : ITenantRepository<MainService, Guid, Guid>,
    IAsyncTenantRepository<MainService, Guid, Guid>
{
    Task<MainService?> GetByIdAsync(Guid id, bool asNoTracking = true, CancellationToken cancellationToken = default);
    Task<MainService?> GetByIdWithVehiclesAsync(Guid id, bool asNoTracking = true, CancellationToken cancellationToken = default);
    IQueryable<MainService> GetByVehicleIdWithUser(Guid vehicleId, Guid userId, bool asNoTracking = true);
    IQueryable<MainService> GetWithVehicle(bool asNoTracking = true);
    Task<InvoiceParty?> GetInvoiceSellerAsync(Guid tenantId, CancellationToken cancellationToken);
    Task<InvoiceParty?> GetInvoiceBuyerAsync(Guid accountOwnerId, bool isCustomer, CancellationToken cancellationToken);
}
