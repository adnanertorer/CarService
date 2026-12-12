using Adoroid.CarService.Application.Features.MainServices.Abstracts;
using Adoroid.CarService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Poseidon.Core.Contracts.Auth;
using Poseidon.Core.Contracts.Tenancy;
using Poseidon.Core.Repositories.Tenancy;

namespace Adoroid.CarService.Persistence.Repositories;

public class MainServiceRepository(CarServiceDbContext dbContext, ICurrentUserProvider<Guid> currentUserProvider,
    ICurrentTenantProvider<Guid> currentTenantProvider) :
    TenantRepositoryBase<MainService, Guid, CarServiceDbContext, Guid>
        (dbContext, currentUserProvider, currentTenantProvider, dbContext.UsesSaveChangesAudit), IMainServiceRepository
{
    public Task<InvoiceParty?> GetInvoiceSellerAsync(Guid tenantId, CancellationToken cancellationToken) =>
        dbContext.Companies.AsNoTracking().Where(company => company.Id == tenantId)
            .Select(company => new InvoiceParty(company.CompanyName, company.CompanyAddress,
                company.District == null ? null : company.District.Name, company.City == null ? null : company.City.Name,
                company.TaxOffice, company.TaxNumber, company.CompanyPhone, company.CompanyEmail))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<InvoiceParty?> GetInvoiceBuyerAsync(Guid accountOwnerId, bool isCustomer, CancellationToken cancellationToken) =>
        isCustomer
            ? dbContext.Customers.AsNoTracking().Where(customer => customer.Id == accountOwnerId)
                .Select(customer => new InvoiceParty(customer.Name + " " + customer.Surname, customer.Address,
                    customer.District.Name, customer.City.Name, customer.TaxOffice, customer.TaxNumber, customer.Phone, customer.Email))
                .SingleOrDefaultAsync(cancellationToken)
            : dbContext.MobileUsers.AsNoTracking().Where(user => user.Id == accountOwnerId)
                .Select(user => new InvoiceParty(user.Name + " " + user.Surname, user.Address, user.District.Name,
                    user.City.Name, null, null, user.PhoneNumber, user.Email)).SingleOrDefaultAsync(cancellationToken);

    public IQueryable<MainService> GetWithVehicle(bool asNoTracking = true)
    {
        var query = Query()
             .Include(i => i.Vehicle)
                 .ThenInclude(v => v.VehicleUsers)
             .Where(i => i.Vehicle != null);

        return asNoTracking ? query.AsNoTracking() : query;
    }

    public async Task<MainService?> GetByIdAsync(Guid id, bool asNoTracking = true, CancellationToken cancellationToken = default)
    {
        var query = BuildQuery(include: null, withDeleted: false, enableTracking: !asNoTracking);

        return await query
            .Include(i => i.Vehicle)
            .FirstOrDefaultAsync(predicate: c => c.Id == id, cancellationToken);
    }

    public async Task<MainService?> GetByIdWithVehiclesAsync(Guid id, bool asNoTracking = true, CancellationToken cancellationToken = default)
    {
        return await GetAsync(i => i.Id == id,
            include: query => query.Include(i => i.Vehicle).ThenInclude(v => v!.VehicleUsers),
            enableTracking: !asNoTracking, cancellationToken: cancellationToken);
    }

    public IQueryable<MainService> GetByVehicleIdWithUser(Guid vehicleId, Guid userId, bool asNoTracking = true)
    {
        var query = Query()
            .Include(i => i.Vehicle)
            .ThenInclude(v => v!.VehicleUsers)
            .Where(i => i.VehicleId == vehicleId &&
                        i.Vehicle!.VehicleUsers.Any(vu => vu.UserId == userId));

        return asNoTracking ? query.AsNoTracking() : query;
    }
}
