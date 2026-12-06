using Adoroid.CarService.Application.Features.Customers.Dtos;
using Adoroid.CarService.Domain.Entities;
using Poseidon.Core.Contracts.Tenancy;
using Poseidon.Core.Repositories.Paging;

namespace Adoroid.CarService.Application.Features.Customers.Abstracts;

public interface ICustomerRepository : ITenantRepository<Customer, Guid, Guid>, IAsyncTenantRepository<Customer, Guid, Guid>
{
    Task<(Customer Customer, List<(VehicleUser VehicleUser, Vehicle Vehicle)> VehicleUsers)>
        GetWithVehicleUsersAsync(Guid customerId, CancellationToken cancellationToken);
    Task<bool> IsExistingSameInfo(string phone, string? email, Guid? customerId = null, CancellationToken cancellationToken = default);

    Task<bool> IsCustomerExistsAsync(string phone, string? email,
        CancellationToken cancellationToken = default);
    Task<Customer?> GetByIdAsync(Guid customerId, bool asNoTracking = true, 
        CancellationToken cancellationToken = default);

    Task<Customer?> GetByMobileUserIdAsync(Guid mobileUserId, bool asNoTracking = true,
        CancellationToken cancellationToken = default);

    Task<Paginate<Customer>> GetAllWithIncludes(int pageSize, int pageNumber, CancellationToken cancellationToken = default);
    Task<string> GetNameByIdAsync(Guid customerId, CancellationToken cancellationToken = default);
    IQueryable<Customer> GetActive();
    Task<Dictionary<Guid, string>> GetCustomerNames(List<Guid> guids, CancellationToken cancellationToken = default);
    Task<Customer?> GetByIdWithIncludesAsync(Guid customerId, bool asNoTracking = true, CancellationToken cancellationToken = default);
    IQueryable<CustomerBasicInfoDto> GetBasicInfo();
}
