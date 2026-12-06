using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Abstractions.Caching;
using Adoroid.CarService.Application.Features.MainServices.Dtos;
using Adoroid.CarService.Application.Features.MainServices.ExceptionMessages;
using Adoroid.CarService.Application.Features.MainServices.MapperExtensions;
using Poseidon.Core.Application.Wrappers;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.MainServices.Queries.GetById;

public record GetByIdMainServiceQuery(Guid Id) : IRequest<Response<MainServiceDto>>;

public class GetEntityByIdMainServiceQueryHandler(IUnitOfWork unitOfWork)
    : IRequestHandler<GetByIdMainServiceQuery, Response<MainServiceDto>>
{
    public async Task<Response<MainServiceDto>> Handle(GetByIdMainServiceQuery request, CancellationToken cancellationToken)
    {
        var entity = await unitOfWork.MainServices.GetByIdWithVehiclesAsync(request.Id, true, cancellationToken);

        if (entity == null || entity.Vehicle == null || entity.Vehicle.VehicleUsers == null) // Mutlaka bir kullanıcıya ait olması gerekir
            return Response<MainServiceDto>.Fail(BusinessExceptionMessages.NotFound);

        return Response<MainServiceDto>.Success(entity.FromEntity());
    }
}


