using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Application.Common.Abstractions.Caching;
using Adoroid.CarService.Application.Common.Extensions;
using Adoroid.CarService.Application.Features.Bookings.Dtos;
using Adoroid.CarService.Application.Features.Bookings.MapperExtensions;
using Poseidon.Core.Application.Requests;
using Poseidon.Core.Application.Wrappers;
using Poseidon.Core.Repositories.Paging;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.Bookings.Qeries.GetByMobileUserIdQuery;

public record GetByMobileUserIdAsyncQuery(PageRequest PageRequest) : IRequest<Response<Paginate<BookingDto>>>;

public class GetByMobileUserIdAsyncQueryHandler(IUnitOfWork unitOfWork, ICacheService cacheService, ICurrentUser currentUser) :
    IRequestHandler<GetByMobileUserIdAsyncQuery, Response<Paginate<BookingDto>>>
{
    public async Task<Response<Paginate<BookingDto>>> Handle(GetByMobileUserIdAsyncQuery request, CancellationToken cancellationToken)
    {
        var validUserId = currentUser.ValidUserId();

        var redisBookingKey = $"booking:forMobileUser:{validUserId}";
        var list = await cacheService.GetOrSetListAsync<List<BookingDto>>(redisBookingKey, async () =>
        {
            var bookings = await unitOfWork.Bookings.GetByMobileUserIdAsync(validUserId, cancellationToken: cancellationToken);
            var bookingDtos = bookings.Select(b => b.FromEntity()).ToList();
            return bookingDtos;

        }, TimeSpan.FromHours(18));

        return Response<Paginate<BookingDto>>.Success(list.AsQueryable().ToPaginate(request.PageRequest.PageIndex, request.PageRequest.PageSize));
    }
}