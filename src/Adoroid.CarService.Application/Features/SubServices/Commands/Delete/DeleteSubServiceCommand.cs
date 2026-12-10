using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Application.Common.Extensions;
using Adoroid.CarService.Application.Features.Stock;
using Adoroid.CarService.Application.Features.SubServices.ExceptionMessages;
using Poseidon.Core.Application.Wrappers;
using Microsoft.Extensions.Logging;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.SubServices.Commands.Delete;

public record DeleteSubServiceCommand(Guid Id) : IRequest<Response<Guid>>;

public class DeleteSubServiceCommandHandler(IUnitOfWork unitOfWork, ICurrentUser currentUser,
    ILogger<DeleteSubServiceCommandHandler> logger, IStockRepository stock)
    : IRequestHandler<DeleteSubServiceCommand, Response<Guid>>
{
    public async Task<Response<Guid>> Handle(DeleteSubServiceCommand request, CancellationToken cancellationToken)
    {
        var entity = await unitOfWork.SubServices.GetByIdAsync(request.Id, false, cancellationToken);

        if (entity is null)
            return Response<Guid>.Fail(BusinessExceptionMessages.NotFound);

        var error = await ServiceStockMaterial.RestoreAsync(entity, stock, cancellationToken);
        if (error is not null)
            return Response<Guid>.Fail(error);

        entity.SoftDelete(Guid.Parse(currentUser.Id!));

        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Sub service with id {Id} deleted by user {UserId}", entity.Id, currentUser.Id);

        return Response<Guid>.Success(entity.Id);
    }
}

