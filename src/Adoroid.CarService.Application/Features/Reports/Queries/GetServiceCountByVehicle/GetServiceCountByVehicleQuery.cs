using Adoroid.CarService.Application.Common.Extensions;
using Adoroid.CarService.Application.Features.Reports.Abstracts;
using Adoroid.CarService.Application.Features.Reports.Dtos;
using Poseidon.Core.Application.Wrappers;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.Reports.Queries.GetServiceCountByVehicle;

public record GetServiceCountByVehicleQuery : IRequest<Response<List<VehicleServiceCountDto>>>;

public class GetServiceCountByVehicleQueryHandler(ISubServiceReportRepository repository) : IRequestHandler<GetServiceCountByVehicleQuery, Response<List<VehicleServiceCountDto>>>
{
    public async Task<Response<List<VehicleServiceCountDto>>> Handle(GetServiceCountByVehicleQuery request, CancellationToken cancellationToken)
    {
        var serviceCounts = await repository.GetServiceCountByVehicles(cancellationToken);
        return Response<List<VehicleServiceCountDto>>.Success(serviceCounts);
    }
}
