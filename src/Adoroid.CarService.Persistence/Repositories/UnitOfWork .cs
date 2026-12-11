using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Features.AccountTransactions.Abstracts;
using Adoroid.CarService.Application.Common.ExceptionMessages;
using Adoroid.CarService.Application.Features.Bookings.Abstracts;
using Adoroid.CarService.Application.Features.CashAccounts.Abstracts;
using Adoroid.CarService.Application.Features.Stock.Abstracts;
using Adoroid.CarService.Application.Features.Cities.Abstracts;
using Adoroid.CarService.Application.Features.Companies.Abstracts;
using Adoroid.CarService.Application.Features.CompanyMasterServices.Abstracts;
using Adoroid.CarService.Application.Features.Customers.Abstracts;
using Adoroid.CarService.Application.Features.Districts.Abstracts;
using Adoroid.CarService.Application.Features.Employees.Abstracts;
using Adoroid.CarService.Application.Features.MainServices.Abstracts;
using Adoroid.CarService.Application.Features.MasterServices.Abstracts;
using Adoroid.CarService.Application.Features.MobileUsers.Abstracts;
using Adoroid.CarService.Application.Features.SubServices.Abstracts;
using Adoroid.CarService.Application.Features.Suppliers.Abstracts;
using Adoroid.CarService.Application.Features.Users.Abtracts.Repositories;
using Adoroid.CarService.Application.Features.UserToCompanies.Abstracts;
using Adoroid.CarService.Application.Features.Vehicles.Abstracts;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore;
using Poseidon.Core.Application.Exceptions.Types;
using System.Net;
using Poseidon.Core.Contracts.Auth;
using Poseidon.Core.Contracts.Tenancy;

namespace Adoroid.CarService.Persistence.Repositories;

public class UnitOfWork : IUnitOfWork, IDisposable
{
    private readonly CarServiceDbContext _dbContext;
    private IDbContextTransaction? _transaction;
    public IUserRepository Users { get; }
    public ICompanyReposiyory Companies { get; }
    public IAccountTransactionRepository AccountTransactions { get; }

    public ICustomerRepository Customers { get; set; }

    public IMainServiceRepository MainServices { get; }

    public ISubServiceRepository SubServices { get; }

    public IEmployeeRepository Employees { get; }

    public IMobileUserRepository MobileUsers { get; }

    public IVehicleRepository Vehicles { get; }

    public IVehicleUserRepository VehicleUsers { get; }

    public ICityRepository Cities { get; }

    public IDistrictRepository Districts { get; }

    public ICompanyServiceRepository CompanyServices { get; }

    public IMasterServiceRepository MasterServices { get; }

    public ISupplierRepository Suppliers { get; }

    public IUserToCompanyRepository UserToCompanies { get; }

    public IBookingRepository Bookings { get; }
    public ICashAccountRepository CashAccounts { get; }
    public IStockRepository Stock { get; }

    public UnitOfWork(CarServiceDbContext dbContext, ICurrentUserProvider<Guid> currentUserProvider,
        ICurrentTenantProvider<Guid> currentTenantProvider)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        Users = new UserRepository(_dbContext, currentUserProvider, currentTenantProvider);
        Companies = new CompanyRepository(_dbContext, currentUserProvider, currentTenantProvider);
        AccountTransactions = new AccountTransactionRepository(_dbContext, currentUserProvider, currentTenantProvider);
        Customers = new CustomerRepository(_dbContext, currentUserProvider, currentTenantProvider);
        MainServices = new MainServiceRepository(_dbContext, currentUserProvider, currentTenantProvider);
        SubServices = new SubServiceRepository(_dbContext, currentUserProvider, currentTenantProvider);
        Employees = new EmployeeRepository(_dbContext, currentUserProvider, currentTenantProvider);
        MobileUsers = new MobileUserRepository(_dbContext, currentUserProvider, currentTenantProvider);
        Vehicles = new VehicleRepository(_dbContext, currentUserProvider, currentTenantProvider);
        VehicleUsers = new VehicleUserRepository(_dbContext, currentUserProvider, currentTenantProvider);
        Cities = new CityRepository(_dbContext);
        Districts = new DistrictRepository(_dbContext);
        CompanyServices = new CompanyServiceRepository(_dbContext, currentUserProvider, currentTenantProvider);
        MasterServices = new MasterServiceRepository(_dbContext, currentUserProvider, currentTenantProvider);
        Suppliers = new SupplierRepository(_dbContext, currentUserProvider, currentTenantProvider);
        UserToCompanies = new UserToCompanyRepository(_dbContext, currentUserProvider, currentTenantProvider);
        Bookings = new BookingRepository(_dbContext, currentUserProvider, currentTenantProvider);
        CashAccounts = new CashAccountRepository(_dbContext, currentTenantProvider, currentUserProvider);
        Stock = new StockRepository(_dbContext, currentUserProvider, currentTenantProvider);
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new CustomException(HttpStatusCode.Conflict, PersistenceExceptionMessages.ConcurrencyConflictTitle,
                PersistenceExceptionMessages.ConcurrencyConflict);
        }
    }

    public async Task BeginTransactionAsync(CancellationToken cancellationToken)
    {
        _transaction ??= await _dbContext.Database.BeginTransactionAsync(cancellationToken);
    }

    public async Task CommitAsync(CancellationToken cancellationToken)
    {
        if (_transaction != null)
        {
            await _transaction.CommitAsync(cancellationToken);
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }
    public async Task RollbackAsync(CancellationToken cancellationToken)
    {
        if (_transaction != null)
        {
            await _transaction.RollbackAsync(cancellationToken);
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }

    public void Dispose()
    {
        _transaction?.Dispose();
    }
}
