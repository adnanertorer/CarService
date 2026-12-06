using Adoroid.CarService.Application.Common.Extensions;
using Adoroid.CarService.Application.Features.Reports.Abstracts;
using Adoroid.CarService.Application.Features.Reports.Dtos;
using Poseidon.Core.Application.Wrappers;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.Reports.Queries.GetServiceCountByEmployee;

public record GetServiceCountByEmployeeQuery : IRequest<Response<List<EmployeeServiceCountDto>>>;

public class GetServiceCountByEmployeeQueryHandler(ISubServiceReportRepository subServiceReportRepository) : IRequestHandler<GetServiceCountByEmployeeQuery, Response<List<EmployeeServiceCountDto>>>
{
    public async Task<Response<List<EmployeeServiceCountDto>>> Handle(GetServiceCountByEmployeeQuery request, CancellationToken cancellationToken)
    {
        var serviceCounts = await subServiceReportRepository.GetServiceCountByEmplooye(cancellationToken);

        return Response<List<EmployeeServiceCountDto>>.Success(serviceCounts);
    }
}
