using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Application.Common.Enums;
using Adoroid.CarService.Application.Features.Bookings.Dtos;
using Adoroid.CarService.Application.Features.Bookings.ExceptionMessages;
using Adoroid.CarService.Application.Features.Bookings.MapperExtensions;
using Adoroid.CarService.Domain.Entities;
using Poseidon.Core.Application.Wrappers;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.Bookings.Commands.Create;

public record CreateBookingCommand(DateTime BookingDate, string Title, string Description, string VehicleBrand,
    string VehicleModel, int VehicleYear): IRequest<Response<BookingDto>>;

public class CreateBookingCommandHandler(IUnitOfWork unitOfWork, ICurrentUser currentUser) : IRequestHandler<CreateBookingCommand, Response<BookingDto>>
{
    public async Task<Response<BookingDto>> Handle(CreateBookingCommand request, CancellationToken cancellationToken)
    {
        var booking = new Booking
        {
            BookingDate = request.BookingDate,
            Description = request.Description,
            Status = (int)BookingStatusEnum.Pending,
            MobileUserId = Guid.Parse(currentUser.Id!),
            Title = request.Title,
            VehicleBrand = request.VehicleBrand,
            VehicleModel = request.VehicleModel,
            VehicleYear = request.VehicleYear
        };

        await unitOfWork.Bookings.AddAsync(booking, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Response<BookingDto>.Success(booking.FromEntity());
    }
}
