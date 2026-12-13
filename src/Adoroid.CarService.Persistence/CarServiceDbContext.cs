using Adoroid.CarService.Domain.Entities;
using Adoroid.CarService.Persistence.EntityConfiguration;
using Adoroid.CarService.Persistence.Interceptors;
using Microsoft.EntityFrameworkCore;
using Poseidon.Core.Contracts.Tenancy;
using Poseidon.Core.Repositories;
using System.Reflection;

namespace Adoroid.CarService.Persistence;

public class CarServiceDbContext : DbContext
{
    private readonly ICurrentTenantProvider<Guid>? _currentTenantProvider;
    private readonly AuditSaveChangesInterceptor? auditInterceptor;
    private Guid? CurrentTenantId
    {
        get
        {
            var tenantId = _currentTenantProvider?.TenantId;
            return tenantId == Guid.Empty ? null : tenantId;
        }
    }
    internal bool UsesSaveChangesAudit => auditInterceptor is not null;

    public CarServiceDbContext(DbContextOptions<CarServiceDbContext> options,
        ICurrentTenantProvider<Guid>? currentTenantProvider = null, AuditSaveChangesInterceptor? auditInterceptor = null)
        : base(options)
    {
        _currentTenantProvider = currentTenantProvider;
        this.auditInterceptor = auditInterceptor;
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        base.OnConfiguring(optionsBuilder);
        if (auditInterceptor is not null)
            optionsBuilder.AddInterceptors(auditInterceptor);
    }


    public DbSet<Company> Companies { get; set; }
    public DbSet<Customer> Customers { get; set; }
    public DbSet<User> Users { get; set; }
    public DbSet<Employee> Employees { get; set; }
    public DbSet<MainService> MainServices { get; set; }
    public DbSet<Vehicle> Vehicles { get; set; }
    public DbSet<Supplier> Suppliers { get; set; }
    public DbSet<SubService> SubServices { get; set; }
    public DbSet<AccountingTransaction> AccountingTransactions { get; set; }
    public DbSet<MasterService> MasterServices { get; set; }
    public DbSet<CompanyService> CompanyServices { get; set; }
    public DbSet<MobileUser> MobileUsers { get; set; }
    public DbSet<City> Cities { get; set; }
    public DbSet<District> Districts { get; set; }
    public DbSet<UserToCompany> UserToCompanies { get; set; }
    public DbSet<VehicleUser> VehicleUsers { get; set; }
    public DbSet<Booking> Bookings { get; set; }
    public DbSet<StockCategory> StockCategories { get; set; }
    public DbSet<StockItem> StockItems { get; set; }
    public DbSet<StockPurchase> StockPurchases { get; set; }
    public DbSet<StockReturn> StockReturns { get; set; }
    public DbSet<StockConsumption> StockConsumptions { get; set; }
    public DbSet<CashAccount> CashAccounts { get; set; }
    public DbSet<CashEntry> CashEntries { get; set; }


    protected override void OnModelCreating(ModelBuilder modelBuilder)
   {
        modelBuilder.ApplyConfiguration(new CompanyConfiguration());
        modelBuilder.Entity<Company>()
            .HasQueryFilter(RepositoryQueryFilters.TenantFilter, company => company.TenantId == CurrentTenantId)
            .HasQueryFilter(RepositoryQueryFilters.SoftDeletion, company => !company.IsDeleted);

        modelBuilder.ApplyConfiguration(new CustomerConfiguration());
        modelBuilder.Entity<Customer>()
            .HasQueryFilter(RepositoryQueryFilters.TenantFilter, customer => customer.TenantId == CurrentTenantId)
            .HasQueryFilter(RepositoryQueryFilters.SoftDeletion, customer => !customer.IsDeleted);

        modelBuilder.ApplyConfiguration(new UserConfiguration());
        modelBuilder.Entity<User>()
            .HasQueryFilter(RepositoryQueryFilters.TenantFilter, user => user.TenantId == CurrentTenantId)
            .HasQueryFilter(RepositoryQueryFilters.SoftDeletion, user => !user.IsDeleted);

        modelBuilder.ApplyConfiguration(new EmployeeConfiguration());
        modelBuilder.Entity<Employee>()
            .HasQueryFilter(RepositoryQueryFilters.TenantFilter, employee => employee.TenantId == CurrentTenantId)
            .HasQueryFilter(RepositoryQueryFilters.SoftDeletion, employee => !employee.IsDeleted);

        modelBuilder.ApplyConfiguration(new MainServiceConfiguration());
        modelBuilder.Entity<MainService>()
            .HasQueryFilter(RepositoryQueryFilters.TenantFilter, mainService => mainService.TenantId == CurrentTenantId)
            .HasQueryFilter(RepositoryQueryFilters.SoftDeletion, mainService => !mainService.IsDeleted);

        modelBuilder.ApplyConfiguration(new VehicleConfiguration());
        modelBuilder.Entity<Vehicle>()
            .HasQueryFilter(RepositoryQueryFilters.TenantFilter, vehicle => vehicle.TenantId == CurrentTenantId)
            .HasQueryFilter(RepositoryQueryFilters.SoftDeletion, vehicle => !vehicle.IsDeleted);

        modelBuilder.ApplyConfiguration(new SupplierConfiguration());
        modelBuilder.Entity<Supplier>()
            .HasQueryFilter(RepositoryQueryFilters.TenantFilter, supplier => supplier.TenantId == CurrentTenantId)
            .HasQueryFilter(RepositoryQueryFilters.SoftDeletion, supplier => !supplier.IsDeleted);

        modelBuilder.ApplyConfiguration(new SubServiceConfiguration());
        modelBuilder.Entity<SubService>()
            .HasQueryFilter(RepositoryQueryFilters.TenantFilter, subService => subService.TenantId == CurrentTenantId)
            .HasQueryFilter(RepositoryQueryFilters.SoftDeletion, subService => !subService.IsDeleted);

        modelBuilder.ApplyConfiguration(new AccountingTransactionConfiguration());
        modelBuilder.Entity<AccountingTransaction>()
            .HasQueryFilter(RepositoryQueryFilters.TenantFilter, accountingTransaction => accountingTransaction.TenantId == CurrentTenantId)
            .HasQueryFilter(RepositoryQueryFilters.SoftDeletion, accountingTransaction => !accountingTransaction.IsDeleted);

        modelBuilder.ApplyConfiguration(new MasterServiceConfiguration());
        modelBuilder.Entity<MasterService>()
            .HasQueryFilter(RepositoryQueryFilters.TenantFilter, masterService => masterService.TenantId == CurrentTenantId)
            .HasQueryFilter(RepositoryQueryFilters.SoftDeletion, masterService => !masterService.IsDeleted);

        modelBuilder.ApplyConfiguration(new CompanyServiceConfiguration());
        modelBuilder.Entity<CompanyService>()
            .HasQueryFilter(RepositoryQueryFilters.TenantFilter, companyService => companyService.TenantId == CurrentTenantId)
            .HasQueryFilter(RepositoryQueryFilters.SoftDeletion, companyService => !companyService.IsDeleted);

        modelBuilder.ApplyConfiguration(new MobileUserConfiguration());
        modelBuilder.Entity<MobileUser>()
            .HasQueryFilter(RepositoryQueryFilters.TenantFilter, mobileUser => mobileUser.TenantId == CurrentTenantId)
            .HasQueryFilter(RepositoryQueryFilters.SoftDeletion, mobileUser => !mobileUser.IsDeleted);

        modelBuilder.ApplyConfiguration(new UserToCompanyConfiguration());
        modelBuilder.Entity<UserToCompany>()
            .HasQueryFilter(RepositoryQueryFilters.TenantFilter, userToCompany => userToCompany.TenantId == CurrentTenantId)
            .HasQueryFilter(RepositoryQueryFilters.SoftDeletion, userToCompany => !userToCompany.IsDeleted);

        modelBuilder.ApplyConfiguration(new VehicleConfiguration());
        modelBuilder.Entity<Vehicle>()
            .HasQueryFilter(RepositoryQueryFilters.TenantFilter, vehicle => vehicle.TenantId == CurrentTenantId)
            .HasQueryFilter(RepositoryQueryFilters.SoftDeletion, vehicle => !vehicle.IsDeleted);

        modelBuilder.ApplyConfiguration(new BookingConfiguration());
        modelBuilder.Entity<Booking>()
            .HasQueryFilter(RepositoryQueryFilters.TenantFilter, booking => booking.TenantId == CurrentTenantId)
            .HasQueryFilter(RepositoryQueryFilters.SoftDeletion, booking => !booking.IsDeleted);
        
        modelBuilder.ApplyConfiguration(new VehicleUserConfiguration());
        modelBuilder.Entity<VehicleUser>()
            .HasQueryFilter(RepositoryQueryFilters.TenantFilter, vehicleUser => vehicleUser.TenantId == CurrentTenantId)
            .HasQueryFilter(RepositoryQueryFilters.SoftDeletion, vehicleUser => !vehicleUser.IsDeleted);

        modelBuilder.Entity<StockCategory>()
            .HasQueryFilter(RepositoryQueryFilters.TenantFilter, category => category.TenantId == CurrentTenantId)
            .HasQueryFilter(RepositoryQueryFilters.SoftDeletion, category => !category.IsDeleted);

        modelBuilder.Entity<StockItem>()
            .HasQueryFilter(RepositoryQueryFilters.TenantFilter, item => item.TenantId == CurrentTenantId)
            .HasQueryFilter(RepositoryQueryFilters.SoftDeletion, item => !item.IsDeleted);

        modelBuilder.Entity<StockPurchase>()
            .HasQueryFilter(RepositoryQueryFilters.TenantFilter, purchase => purchase.TenantId == CurrentTenantId)
            .HasQueryFilter(RepositoryQueryFilters.SoftDeletion, purchase => !purchase.IsDeleted);

        modelBuilder.Entity<StockReturn>()
            .HasQueryFilter(RepositoryQueryFilters.TenantFilter, entry => entry.TenantId == CurrentTenantId)
            .HasQueryFilter(RepositoryQueryFilters.SoftDeletion, entry => !entry.IsDeleted);

        modelBuilder.Entity<StockConsumption>()
            .HasQueryFilter(RepositoryQueryFilters.TenantFilter, consumption => consumption.TenantId == CurrentTenantId)
            .HasQueryFilter(RepositoryQueryFilters.SoftDeletion, consumption => !consumption.IsDeleted);

        modelBuilder.Entity<CashAccount>()
            .HasQueryFilter(RepositoryQueryFilters.TenantFilter, account => account.TenantId == CurrentTenantId)
            .HasQueryFilter(RepositoryQueryFilters.SoftDeletion, account => !account.IsDeleted);

        modelBuilder.Entity<CashEntry>()
            .HasQueryFilter(RepositoryQueryFilters.TenantFilter, entry => entry.TenantId == CurrentTenantId)
            .HasQueryFilter(RepositoryQueryFilters.SoftDeletion, entry => !entry.IsDeleted);

        modelBuilder.ApplyConfigurationsFromAssembly(assembly: Assembly.GetExecutingAssembly());
    }
}
