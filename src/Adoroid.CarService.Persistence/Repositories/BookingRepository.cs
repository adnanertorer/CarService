using Adoroid.CarService.Application.Features.Bookings.Abstracts;
using Adoroid.CarService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Poseidon.Core.Contracts.Auth;
using Poseidon.Core.Contracts.Tenancy;
using Poseidon.Core.Repositories.Tenancy;

namespace Adoroid.CarService.Persistence.Repositories;

public class BookingRepository(CarServiceDbContext dbContext, ICurrentUserProvider<Guid> currentUserProvider,
    ICurrentTenantProvider<Guid> currentTenantProvider) :
    TenantRepositoryBase<Booking, Guid, CarServiceDbContext, Guid>
    (dbContext, currentUserProvider, currentTenantProvider, dbContext.UsesSaveChangesAudit), IBookingRepository
{
    public async Task<IEnumerable<Booking>> GetAllAsync(bool asNoTracking = true, CancellationToken cancellationToken = default)
    {
        return await BuildQuery(query => query.Include(i => i.MobileUser), withDeleted: false,
            enableTracking: !asNoTracking).ToListAsync(cancellationToken);
    }

    public async Task<Booking?> GetByIdAsync(Guid id, bool asNoTracking = true, CancellationToken cancellationToken = default)
    {
        return await GetAsync(i => i.Id == id,
            include: query => query.Include(i => i.MobileUser).Include(i => i.Company),
            enableTracking: !asNoTracking, cancellationToken: cancellationToken);
    }

    public async Task<IEnumerable<Booking>> GetByMobileUserIdAsync(Guid mobileUserId, bool asNoTracking = true, CancellationToken cancellationToken = default)
    {
        return await BuildQuery(query => query.Include(i => i.Company), withDeleted: false, enableTracking: !asNoTracking)
            .Where(i => i.MobileUserId == mobileUserId)
            .ToListAsync(cancellationToken);
    }
}
