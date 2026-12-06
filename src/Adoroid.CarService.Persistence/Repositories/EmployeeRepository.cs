using Adoroid.CarService.Application.Features.Employees.Abstracts;
using Adoroid.CarService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Poseidon.Core.Contracts.Auth;
using Poseidon.Core.Contracts.Tenancy;
using Poseidon.Core.Repositories.Tenancy;

namespace Adoroid.CarService.Persistence.Repositories;

public class EmployeeRepository(CarServiceDbContext dbContext, ICurrentUserProvider<Guid> currentUserProvider,
    ICurrentTenantProvider<Guid> currentTenantProvider) :
    TenantRepositoryBase<Employee, Guid, CarServiceDbContext, Guid>
        (dbContext, currentUserProvider, currentTenantProvider, dbContext.UsesSaveChangesAudit), IEmployeeRepository
{
    public async Task<Employee?> GetByIdAsync(Guid id, bool asNoTracking = true, CancellationToken cancellationToken = default)
    {
        return await GetAsync(i => i.Id == id, enableTracking: !asNoTracking, cancellationToken: cancellationToken);
    }
    public async Task<bool> AnyAsync(string name, string surname, string? email, string phone, CancellationToken cancellationToken = default)
    {
        return await Query()
            .AsNoTracking()
            .Where(i => i.Name == name && i.Surname == surname)
            .Where(c => c.PhoneNumber == phone || c.Email == email)
            .AnyAsync(cancellationToken);
    }

    public IQueryable<Employee> GetAll(bool asNoTracking = true, CancellationToken cancellationToken = default)
    {
        return BuildQuery(include: null, withDeleted: false, enableTracking: !asNoTracking);
    }

    public async Task<bool> IsExistingSameInfo(string phone, string? email, Guid employeeId, CancellationToken cancellationToken = default)
    {
        return await Query()
            .AsNoTracking()
            .Where(c => c.IsActive)
            .Where(c => c.PhoneNumber == phone || c.Email == email)
            .Where(c => c.Id != employeeId)
            .AnyAsync(cancellationToken);
    }
}