using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Application.Features.CompanyMasterServices.Dtos;
using Adoroid.CarService.Application.Features.CompanyMasterServices.ExceptionMessages;
using Adoroid.CarService.Application.Features.CompanyMasterServices.MapperExtensions;
using Poseidon.Core.Application.Wrappers;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.CompanyMasterServices.Commands.Update;

public record UpdateCompanyServiceCommand(Guid Id, Guid MasterServiceId) : IRequest<Response<CompanyServiceDto>>;

public class UpdateCompanyServiceCommandHandler(IUnitOfWork unitOfWork, ICurrentUser currentUser)
    : IRequestHandler<UpdateCompanyServiceCommand, Response<CompanyServiceDto>>
{
    public async Task<Response<CompanyServiceDto>> Handle(UpdateCompanyServiceCommand request, CancellationToken cancellationToken)
    {
        var entity = await unitOfWork.CompanyServices.GetById(request.Id, false, cancellationToken);

        if (entity is null)
            return Response<CompanyServiceDto>.Fail(BusinessExceptionMessages.NotFound);

        entity.MasterServiceId = request.MasterServiceId;
        entity.MarkAsUpdated(Guid.Parse(currentUser.Id!));

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Response<CompanyServiceDto>.Success(entity.FromEntity());
    }
}

