using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Application.Common.Enums;
using Adoroid.CarService.Application.Common.Extensions;
using Adoroid.CarService.Application.Features.MainServices.Dtos;
using Adoroid.CarService.Application.Features.MainServices.ExceptionMessages;
using Adoroid.CarService.Application.Features.MainServices.MapperExtensions;
using Adoroid.CarService.Domain.Entities;
using Poseidon.Core.Application.Wrappers;
using Microsoft.Extensions.Logging;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.MainServices.Commands.Create;

public record CreateMainServiceCommand(Guid VehicleId, decimal Kilometer, DateTime ServiceDate, string? Description) : IRequest<Response<MainServiceDto>>;

public class CreateMainServiceCommandHandler(IUnitOfWork unitOfWork, ICurrentUser currentUser, ILogger<CreateMainServiceCommandHandler> logger) 
    : IRequestHandler<CreateMainServiceCommand, Response<MainServiceDto>>
{
    public async Task<Response<MainServiceDto>> Handle(CreateMainServiceCommand request, CancellationToken cancellationToken)
    {
        var vehicle = await unitOfWork.Vehicles.GetByIdAsync(request.VehicleId, true, cancellationToken);

        if (vehicle is null)
            return Response<MainServiceDto>.Fail(BusinessExceptionMessages.VehicleNotFound);

        var entity = new MainService
        {
            Cost = 0,
            MaterialCost = 0,
            Description = request.Description,
            ServiceDate = MainServiceCalendar.StartOfDayUtc(MainServiceCalendar.GetDay(request.ServiceDate)),
            VehicleId = request.VehicleId,
            ServiceStatus = (int)MainServiceStatusEnum.Opened,
            Kilometers = request.Kilometer
        };

        var result = await unitOfWork.MainServices.AddAsync(entity, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("New main service created with id {Id} for vehicle {VehicleId} by user {UserId}", result.Id, vehicle.Id, currentUser.Id);

        result.Vehicle = vehicle;

        var resultDto = result.FromEntity();

        return Response<MainServiceDto>.Success(resultDto);
    }
}
