using Adoroid.CarService.Application.Common.Abstractions;
using Poseidon.Core.Contracts.Tenancy;
using Adoroid.CarService.Application.Common.Abstractions.Caching;
using Adoroid.CarService.Application.Common.Extensions;
using Adoroid.CarService.Application.Features.Bookings.Dtos;
using Adoroid.CarService.Application.Features.Bookings.MapperExtensions;
using Adoroid.Core.Application.Requests;
using Adoroid.Core.Application.Wrappers;
using Adoroid.Core.Repository.Paging;
using MinimalMediatR.Core;

namespace Adoroid.CarService.Application.Features.Bookings.Qeries.GetTenantBookings;

public record GetTenantBookingsQuery(PageRequest PageRequest) : IRequest<Response<Paginate<BookingDto>>>;

public class GetTenantBookingsQueryHandler(IUnitOfWork unitOfWork, ICacheService cacheService, ICurrentTenantProvider<Guid> currentTenantProvider) : IRequestHandler<GetTenantBookingsQuery, Response<Paginate<BookingDto>>>
{
    public async Task<Response<Paginate<BookingDto>>> Handle(GetTenantBookingsQuery request, CancellationToken cancellationToken)
    {
        var tenantId = currentTenantProvider.RequireTenantId();

        var redisBookingKey = $"booking:forTenant:{tenantId}";

        var list = await cacheService.GetOrSetListAsync<List<BookingDto>>(redisBookingKey, async () =>
        {
            var bookings = await unitOfWork.Bookings.GetAllAsync(asNoTracking: true, cancellationToken: cancellationToken);

            var bookingDtos = bookings.Select(b => b.FromEntity()).ToList();

            return bookingDtos;
        }, TimeSpan.FromHours(18));

        return Response<Paginate<BookingDto>>.Success(list.AsQueryable().ToPaginate(request.PageRequest.PageIndex, request.PageRequest.PageSize));
    }
}
