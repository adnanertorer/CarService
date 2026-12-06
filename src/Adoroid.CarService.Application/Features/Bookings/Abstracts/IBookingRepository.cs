using Adoroid.CarService.Domain.Entities;
using Poseidon.Core.Contracts.Tenancy;

namespace Adoroid.CarService.Application.Features.Bookings.Abstracts;

public interface IBookingRepository : ITenantRepository<Booking, Guid, Guid>,
    IAsyncTenantRepository<Booking, Guid, Guid>
{
    Task<Booking?> GetByIdAsync(Guid id, bool asNoTracking = true, CancellationToken cancellationToken = default);
    Task<IEnumerable<Booking>> GetAllAsync(bool asNoTracking = true, CancellationToken cancellationToken = default);
    Task<IEnumerable<Booking>> GetByMobileUserIdAsync(Guid mobileUserId, bool asNoTracking = true, CancellationToken cancellationToken = default);
}
