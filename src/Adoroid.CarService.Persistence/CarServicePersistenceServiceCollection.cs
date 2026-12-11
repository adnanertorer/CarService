using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Features.Reports.Abstracts;
using Adoroid.CarService.Application.Features.CashAccounts;
using Adoroid.CarService.Application.Features.Stock;
using Adoroid.CarService.Persistence.Interceptors;
using Adoroid.CarService.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Adoroid.CarService.Persistence;

public static class CarServicePersistenceServiceCollection
{
    public static IServiceCollection AddCarServicePersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<ISubServiceReportRepository, SubServiceReportRepository>();
        services.AddScoped<IStockRepository, StockRepository>();
        services.AddScoped<ICashAccountRepository, CashAccountRepository>();
        services.AddDbContext<CarServiceDbContext>(options =>
        {
            var connectionString = configuration.GetConnectionString("DefaultConnectionString");
            var host = configuration["Postgres:Host"];
            if (!string.IsNullOrWhiteSpace(host))
                connectionString = new NpgsqlConnectionStringBuilder(connectionString) { Host = host }.ConnectionString;

            options.UseNpgsql(connectionString);
        });

        services.AddScoped<AuditSaveChangesInterceptor>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}
