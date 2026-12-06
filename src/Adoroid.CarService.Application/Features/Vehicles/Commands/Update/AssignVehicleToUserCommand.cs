using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Application.Common.Enums;
using Adoroid.CarService.Application.Features.Vehicles.Dtos;
using Adoroid.CarService.Application.Features.Vehicles.ExceptionMessages;
using Adoroid.CarService.Application.Features.Vehicles.MapperExtensions;
using Poseidon.Core.Application.Wrappers;
using Microsoft.Extensions.Logging;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.Vehicles.Commands.Update;

public record AssignVehicleToUserCommand(Guid VehicleId) 
    : IRequest<Response<VehicleDto>>;

public class AssingVehicleToUserCommandHandler(IUnitOfWork unitOfWork, ICurrentUser currentUser, ILogger<AssingVehicleToUserCommandHandler> logger)
    : IRequestHandler<AssignVehicleToUserCommand, Response<VehicleDto>>
{
    public async Task<Response<VehicleDto>> Handle(AssignVehicleToUserCommand request, CancellationToken cancellationToken)
    {
        var userId = Guid.Parse(currentUser.Id!);

        var vehicle = await unitOfWork.Vehicles.GetByIdWithMainServiceAsync(request.VehicleId, true, cancellationToken);

        if (vehicle is null)
            return Response<VehicleDto>.Fail(BusinessExceptionMessages.NotFound);

        //kendisine atanmis gecici kullanicilari buluyoruz
        var vehicleTemporaryUsers = await unitOfWork.VehicleUsers.GetVehicleUsersByType(request.VehicleId, (int)VehicleUserTypeEnum.Temporary, cancellationToken);

        if (!vehicleTemporaryUsers.Any())
            return Response<VehicleDto>.Fail(BusinessExceptionMessages.VehicleUserRecordNotFound);

        var vehicleUser = vehicleTemporaryUsers.First(); // ilk kaydi aliyoruz

        var oldUserId = vehicleUser.UserId; //eski id alınıyor, customer tablo bakılacak.
                                            //Customer tablosundaki customerId ile eşleşen userId ise,
                                            //customer tablosundaki mobileuserId ve bilgiler güncellenecek.

        vehicleUser.UserId = userId; //mobil kullanicinin id'si atanıyor
        vehicleUser.UserTypeId = (int)VehicleUserTypeEnum.Master;
        vehicleUser.MarkAsUpdated(userId);
       
        
        foreach (var item in vehicleTemporaryUsers.Where(i => i.UserId != userId))
        {
            item.SoftDelete(userId);
        }

        // Eğer eski kullanıcı bir müşteri ise, müşteri tablosundaki userId ve bilgileri güncelle
        var currentCustomer = await unitOfWork.Customers.GetByIdAsync(oldUserId, false, cancellationToken);

        if (currentCustomer is null)
            return Response<VehicleDto>.Fail(BusinessExceptionMessages.CustomerNotFound);

        var mobileUser = await unitOfWork.MobileUsers.GetByIdAsync(oldUserId, false, cancellationToken);

        if (mobileUser is null)
            return Response<VehicleDto>.Fail(BusinessExceptionMessages.MobileUserNotFound);

        currentCustomer.MobileUserId = userId;
        currentCustomer.Name = mobileUser.Name;
        currentCustomer.Surname = mobileUser.Surname;
        currentCustomer.Email = mobileUser.Email;
        currentCustomer.Phone = mobileUser.PhoneNumber;
        currentCustomer.Address = mobileUser.Address;
        currentCustomer.CityId = mobileUser.CityId;
        currentCustomer.DistrictId = mobileUser.DistrictId;
        currentCustomer.MarkAsUpdated(userId);

        await unitOfWork.SaveChangesAsync(cancellationToken);


        logger.LogInformation("Vehicle {VehicleId} assigned to user {UserId}", request.VehicleId, userId);

        return Response<VehicleDto>.Success(vehicle.FromEntity());
    }
}

