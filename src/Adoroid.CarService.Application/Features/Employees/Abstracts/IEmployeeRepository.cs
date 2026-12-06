using Adoroid.CarService.Domain.Entities;
using Poseidon.Core.Contracts.Tenancy;

namespace Adoroid.CarService.Application.Features.Employees.Abstracts;

public interface IEmployeeRepository : ITenantRepository<Employee, Guid, Guid>,
    IAsyncTenantRepository<Employee, Guid, Guid>
{
    Task<Employee?> GetByIdAsync(Guid id, bool asNoTracking = true, CancellationToken cancellationToken = default);
    Task<bool> AnyAsync(string name, string surname, string? email, string phone, CancellationToken cancellationToken = default);
    IQueryable<Employee> GetAll(bool asNoTracking = true, CancellationToken cancellationToken = default);
    Task<bool> IsExistingSameInfo(string phone, string? email, Guid employeeId, CancellationToken cancellationToken = default);
}
