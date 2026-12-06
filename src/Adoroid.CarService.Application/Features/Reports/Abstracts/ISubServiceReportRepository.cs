using Adoroid.CarService.Application.Features.Reports.Dtos;

namespace Adoroid.CarService.Application.Features.Reports.Abstracts;

public interface ISubServiceReportRepository
{
    Task<List<EmployeeServiceCountDto>> GetServiceCountByEmplooye(CancellationToken cancellationToken = default);
    Task<List<VehicleServiceCountDto>> GetServiceCountByVehicles(CancellationToken cancellationToken = default);
}
