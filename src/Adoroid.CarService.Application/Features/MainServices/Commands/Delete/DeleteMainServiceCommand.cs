using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Application.Common.Extensions;
using Adoroid.CarService.Application.Features.SubServices;
using Adoroid.CarService.Application.Features.MainServices.ExceptionMessages;
using Poseidon.Core.Application.Wrappers;
using Microsoft.Extensions.Logging;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.MainServices.Commands.Delete
{
    public record DeleteMainServiceCommand(Guid Id) : IRequest<Response<Guid>>;

    public class DeleteMainServiceCommandHandler(IUnitOfWork unitOfWork, ICurrentUser currentUser,
        ILogger<DeleteMainServiceCommandHandler> logger)
        : IRequestHandler<DeleteMainServiceCommand, Response<Guid>>
    {
        public async Task<Response<Guid>> Handle(DeleteMainServiceCommand request, CancellationToken cancellationToken)
        {
            var entity = await unitOfWork.MainServices.GetByIdAsync(request.Id, false, cancellationToken);

            if (entity is null)
                return Response<Guid>.Fail(BusinessExceptionMessages.NotFound);

            if (entity.Invoice is not null)
                return Response<Guid>.Fail(BusinessExceptionMessages.InvoicedServiceCannotBeDeleted);

            if ((await unitOfWork.CashAccounts.GetCollectionAsync(request.Id, cancellationToken))?.Collected > 0)
                return Response<Guid>.Fail(BusinessExceptionMessages.CollectedServiceCannotBeDeleted);

            entity.SoftDelete(Guid.Parse(currentUser.Id!));

            var subServices = await unitOfWork.SubServices.GetListByMainServiceIdAsync(request.Id, false, cancellationToken);
            foreach(var item in subServices)
            {
                var error = await ServiceStockMaterial.RestoreAsync(item, unitOfWork.Stock, cancellationToken);
                if (error is not null)
                    return Response<Guid>.Fail(error);

                item.SoftDelete(Guid.Parse(currentUser.Id!));
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);

            logger.LogInformation("Main service with id {Id} deleted by user {UserId}", entity.Id, currentUser.Id);

            return Response<Guid>.Success(entity.Id);
        }
    }
}
