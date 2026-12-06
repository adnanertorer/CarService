using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Application.Features.CompanyMasterServices.ExceptionMessages;
using Poseidon.Core.Application.Wrappers;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.CompanyMasterServices.Commands.Delete;

public record DeleteCompanyServiceCommand(Guid Id) : IRequest<Response<Guid>>;

public class DeleteCompanyServiceCommandHandler(IUnitOfWork unitOfWork, ICurrentUser currentUser)
    : IRequestHandler<DeleteCompanyServiceCommand, Response<Guid>>
{
    public async Task<Response<Guid>> Handle(DeleteCompanyServiceCommand request, CancellationToken cancellationToken)
    {
        var entity = await unitOfWork.CompanyServices.GetById(request.Id, false, cancellationToken);

        if (entity is null)
            return Response<Guid>.Fail(BusinessExceptionMessages.NotFound);

        entity.SoftDelete(Guid.Parse(currentUser.Id!));

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Response<Guid>.Success(entity.Id);
    }
}

