using Adoroid.CarService.Application.Features.Customers.Abstracts;
using Adoroid.CarService.Application.Features.Customers.Dtos;
using Adoroid.CarService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Poseidon.Core.Contracts.Auth;
using Poseidon.Core.Contracts.Tenancy;
using Poseidon.Core.Repositories.Paging;
using Poseidon.Core.Repositories.Tenancy;

namespace Adoroid.CarService.Persistence.Repositories;

public class CustomerRepository(CarServiceDbContext dbContext, ICurrentUserProvider<Guid> currentUserProvider,
    ICurrentTenantProvider<Guid> currentTenantProvider) :
    TenantRepositoryBase<Customer, Guid, CarServiceDbContext, Guid>
    (dbContext, currentUserProvider, currentTenantProvider, dbContext.UsesSaveChangesAudit), ICustomerRepository
{
    public async Task<Paginate<Customer>> GetAllWithIncludes(int pageSize, int pageNumber, CancellationToken cancellationToken = default)
    {
        return await GetListAsync(i => i.IsActive, i => i.OrderBy(i => i.Name).ThenBy(i => i.Id),
            include: i => i.Include(i => i.City).Include(i => i.District).Include(i => i.VehicleUsers),
            index: pageNumber, size: pageSize, enableTracking: false, cancellationToken: cancellationToken);
    }

    public IQueryable<Customer> GetActive()
    {
        return Query().AsNoTracking().Where(i => i.IsActive);
    }

    public IQueryable<CustomerBasicInfoDto> GetBasicInfo()
    {
        return Query()
         .AsNoTracking()
         .Where(c => c.IsActive)
         .OrderBy(c => c.Name).ThenBy(c => c.Surname)
         .Select(i => new CustomerBasicInfoDto
         {
             Id = i.Id,
             FullName = i.Name + " " + i.Surname
         });
    }

    public async Task<Customer?> GetByIdAsync(Guid customerId, bool asNoTracking = true, CancellationToken cancellationToken = default)
    {
        return await GetAsync(i => i.Id == customerId,
            enableTracking: !asNoTracking, cancellationToken: cancellationToken);
    }

    public async Task<Customer?> GetByIdWithIncludesAsync(Guid customerId, bool asNoTracking = true, CancellationToken cancellationToken = default)
    {
        return await GetAsync(i => i.Id == customerId,
            include: query => query.Include(i => i.City).Include(i => i.District),
            enableTracking: !asNoTracking, cancellationToken: cancellationToken);
    }

    public async Task<Customer?> GetByMobileUserIdAsync(Guid mobileUserId, bool asNoTracking = true, CancellationToken cancellationToken = default)
    {
        return await GetAsync(i => i.MobileUserId == mobileUserId,
            enableTracking: !asNoTracking, cancellationToken: cancellationToken);
    }

    public async Task<Dictionary<Guid, string>> GetCustomerNames(List<Guid> guids, CancellationToken cancellationToken)
    {
        return await Query()
            .AsNoTracking()
            .Where(c => guids.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, c => $"{c.Name} {c.Surname}", cancellationToken);
    }

    public async Task<string> GetNameByIdAsync(Guid customerId, CancellationToken cancellationToken)
    {
        var customer = await Query()
            .AsNoTracking()
            .Where(c => c.Id == customerId)
            .Select(c => new { c.Name, c.Surname })
            .FirstOrDefaultAsync(cancellationToken);

        return customer is null ? string.Empty : $"{customer.Name} {customer.Surname}";
    }

    public async Task<(Customer Customer, List<(VehicleUser VehicleUser, Vehicle Vehicle)> VehicleUsers)> GetWithVehicleUsersAsync(Guid customerId, CancellationToken cancellationToken)
    {
        var data = await Query()
             .Where(c => c.Id == customerId)
             .Select(c => new
             {
                 Customer = c,
                 VehicleUsers = c.VehicleUsers
                     .Where(j => (c.MobileUserId != null && j.UserId == c.MobileUserId) || j.UserId == c.Id)
                     .Select(vu => new
                     {
                         VehicleUser = vu,
                         Vehicle = vu.Vehicle
                     }).ToList()
             })
             .FirstOrDefaultAsync(cancellationToken);

        if (data == null)
            return default;

        var result = data.VehicleUsers
            .Select(v => (v.VehicleUser, v.Vehicle))
            .ToList();

        return (data.Customer, result);
    }

    public async Task<bool> IsCustomerExistsAsync(string phone, string? email, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = email?.Trim().ToLowerInvariant();
        return await AnyAsync(i => i.Phone == phone || (normalizedEmail != null && normalizedEmail != "" && i.Email == normalizedEmail),
            enableTracking: false, cancellationToken: cancellationToken);
    }

    public async Task<bool> IsExistingSameInfo(string phone, string? email, Guid? customerId = null, CancellationToken cancellationToken = default)
    {
        return await Query()
            .AsNoTracking()
            .Where(c => c.IsActive)
            .Where(c => c.Phone == phone || c.Email == email)
            .Where(c => c.Id != customerId)
            .AnyAsync(cancellationToken);
    }
}
