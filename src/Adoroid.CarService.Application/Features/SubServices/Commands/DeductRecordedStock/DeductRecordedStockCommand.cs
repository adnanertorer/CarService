using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Application.Common.Enums;
using Adoroid.CarService.Application.Features.SubServices.ExceptionMessages;
using Adoroid.CarService.Domain.Entities;
using Adoroid.CarService.Domain.Enums;
using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Wrappers;

namespace Adoroid.CarService.Application.Features.SubServices.Commands.DeductRecordedStock;

public record DeductRecordedStockCommand(Guid Id) : IRequest<Response<Guid>>;

public class DeductRecordedStockCommandHandler(IUnitOfWork unitOfWork, ICurrentUser currentUser)
    : IRequestHandler<DeductRecordedStockCommand, Response<Guid>>
{
    public async Task<Response<Guid>> Handle(DeductRecordedStockCommand request, CancellationToken ct)
    {
        var service = await unitOfWork.SubServices.GetByIdAsync(request.Id, false, ct);
        if (service is null)
            return Response<Guid>.Fail(BusinessExceptionMessages.NotFound, statusCode: 404);

        var mainService = await unitOfWork.MainServices.GetByIdAsync(service.MainServiceId, false, ct);
        if (mainService is null)
            return Response<Guid>.Fail(BusinessExceptionMessages.MainServiceNotFound, statusCode: 404);

        if (mainService.ServiceStatus == (int)MainServiceStatusEnum.Cancelled)
            return Response<Guid>.Fail(BusinessExceptionMessages.CancelledServiceStock);

        if (service.StockPurchaseCost.HasValue)
            return Response<Guid>.Success(service.Id);

        if (service.StockItemId is not Guid itemId || StockUnits.Find(service.StockUnit) is not { Unit: not StockUnit.Litre } ||
            service.StockQuantity is not > 0)
            return Response<Guid>.Fail(BusinessExceptionMessages.NoRecordedStockUsage);

        var materialCost = service.MaterialCost;
        var error = await ServiceStockMaterial.ApplyAsync(service, itemId, service.StockQuantity, unitOfWork.Stock, ct,
            deductExistingStock: true);
        if (error is not null)
            return Response<Guid>.Fail(error);

        service.MaterialCost = materialCost;
        var actor = Guid.Parse(currentUser.Id!);
        service.MarkAsUpdated(actor);
        mainService.MarkAsUpdated(actor);

        await unitOfWork.SaveChangesAsync(ct);
        return Response<Guid>.Success(service.Id);
    }
}
