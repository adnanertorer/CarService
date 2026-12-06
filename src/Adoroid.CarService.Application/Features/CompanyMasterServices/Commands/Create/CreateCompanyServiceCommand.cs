using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Application.Common.Extensions;
using Adoroid.CarService.Application.Features.CompanyMasterServices.Dtos;
using Adoroid.CarService.Application.Features.CompanyMasterServices.ExceptionMessages;
using Adoroid.CarService.Application.Features.CompanyMasterServices.MapperExtensions;
using Adoroid.CarService.Domain.Entities;
using Poseidon.Core.Application.Wrappers;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.CompanyMasterServices.Commands.Create;


public record CreateCompanyServiceCommand(Guid MasterServiceId) 
    : IRequest<Response<CompanyServiceDto>>;

public class CreateCompanyServiceCommandHandler(IUnitOfWork unitOfWork, ICurrentUser currentUser)
    : IRequestHandler<CreateCompanyServiceCommand, Response<CompanyServiceDto>>
{
    public async Task<Response<CompanyServiceDto>> Handle(CreateCompanyServiceCommand request, CancellationToken cancellationToken)
    {
        var isExist = await unitOfWork.CompanyServices.IsExistAsync(request.MasterServiceId, cancellationToken);

        if (isExist)
            return Response<CompanyServiceDto>.Fail(BusinessExceptionMessages.AlreadyExists);

        var entity = new CompanyService
        {
            MasterServiceId = request.MasterServiceId,
        };

        await unitOfWork.CompanyServices.AddAsync(entity, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Response<CompanyServiceDto>.Success(entity.FromEntity());
    }
}

