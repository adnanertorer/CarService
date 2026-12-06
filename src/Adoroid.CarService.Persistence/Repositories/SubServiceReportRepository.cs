using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Features.Reports.Abstracts;
using Adoroid.CarService.Application.Features.Reports.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Adoroid.CarService.Persistence.Repositories;

public class SubServiceReportRepository(IUnitOfWork unitOfWork) : ISubServiceReportRepository
{
    public async Task<List<EmployeeServiceCountDto>> GetServiceCountByEmplooye(CancellationToken cancellationToken = default)
    {
        var serviceCounts = await unitOfWork.SubServices.Query()
            .AsNoTracking()
            .Include(i => i.MainService)
            .Include(i => i.Employee)
            .Where(s => s.MainService != null && s.Employee != null)
            .GroupBy(s => s.EmployeeId)
            .Select(g => new EmployeeServiceCountDto
            {
                EmployeeId = g.Key,
                EmployeeName = g.FirstOrDefault() != null && g.FirstOrDefault().Employee != null
                    ? $"{g.FirstOrDefault().Employee.Name} {g.FirstOrDefault().Employee.Surname}"
                    : "Unknown",
                ServiceCount = g.Count()
            })
            .ToListAsync(cancellationToken);
        return serviceCounts;
    }

    public async Task<List<VehicleServiceCountDto>> GetServiceCountByVehicles(CancellationToken cancellationToken = default)
    {
        var serviceCounts = await unitOfWork.MainServices.Query()
            .AsNoTracking()
            .Include(i => i.Vehicle)
            .Where(s => s.Vehicle != null)
            .Select(i => new {
                i.VehicleId,
                i.Vehicle!.Brand,
                i.Vehicle.Model,
                i.Vehicle.Plate,
            })
            .GroupBy(s => s.VehicleId)
            .Select(g => new VehicleServiceCountDto
            {
                VehicleId = g.Key,
                Brand = g.FirstOrDefault() != null ? g.FirstOrDefault().Brand : "Unknown",
                Model = g.FirstOrDefault() != null ? g.FirstOrDefault().Model : "Unknown",
                Plate = g.FirstOrDefault() != null ? g.FirstOrDefault().Plate : "Unknown",
                Title = g.FirstOrDefault() != null ? $"{g.FirstOrDefault().Brand} {g.FirstOrDefault().Model} ({g.FirstOrDefault().Plate})" : "Unknown",
                ServiceCount = g.Count()
            })
            .ToListAsync(cancellationToken);
        return serviceCounts;
    }
}
