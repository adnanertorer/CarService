using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Application.Common.Extensions;
using Adoroid.CarService.Application.Features.SubServices.ExceptionMessages;
using Poseidon.Core.Application.Wrappers;
using Microsoft.Extensions.Logging;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.SubServices.Commands.Delete;

public record DeleteSubServiceCommand(Guid Id) : IRequest<Response<Guid>>;

public class DeleteSubServiceCommandHandler(IUnitOfWork unitOfWork, ICurrentUser currentUser,
    ILogger<DeleteSubServiceCommandHandler> logger)
    : IRequestHandler<DeleteSubServiceCommand, Response<Guid>>
{
    public async Task<Response<Guid>> Handle(DeleteSubServiceCommand request, CancellationToken cancellationToken)
    {
        var entity = await unitOfWork.SubServices.GetByIdAsync(request.Id, false, cancellationToken);

        if (entity is null)
            return Response<Guid>.Fail(BusinessExceptionMessages.NotFound);

        var service = await unitOfWork.MainServices.GetByIdAsync(entity.MainServiceId, false, cancellationToken);
        if (service is null)
            return Response<Guid>.Fail(BusinessExceptionMessages.MainServiceNotFound);
        if (service.Invoice is not null)
            return Response<Guid>.Fail(BusinessExceptionMessages.InvoicedServiceCannotChange);

        if ((await unitOfWork.CashAccounts.GetCollectionAsync(entity.MainServiceId, cancellationToken))?.Collected > 0)
            return Response<Guid>.Fail(BusinessExceptionMessages.CollectedServiceItemCannotBeDeleted);

        var error = await ServiceStockMaterial.RestoreAsync(entity, unitOfWork.Stock, cancellationToken);
        if (error is not null)
            return Response<Guid>.Fail(error);

        var userId = Guid.Parse(currentUser.Id!);
        entity.SoftDelete(userId);
        service.MarkAsUpdated(userId);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Sub service with id {Id} deleted by user {UserId}", entity.Id, currentUser.Id);

        return Response<Guid>.Success(entity.Id);
    }
}

