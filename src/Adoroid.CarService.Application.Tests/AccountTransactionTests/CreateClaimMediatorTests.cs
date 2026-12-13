using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Enums;
using Adoroid.CarService.Domain.Enums;
using Adoroid.CarService.Application.Features.AccountTransactions.Commands.Create;
using Adoroid.CarService.Persistence;
using Adoroid.CarService.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Exceptions.Types;
using Poseidon.Core.Application.Extensions;

namespace Adoroid.CarService.Application.Tests.AccountTransactionTests;

public class CreateClaimMediatorTests
{
    [Fact]
    public async Task Send_UsesTheRequestTenantAndRunsValidation()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddCarServiceApplication(new ConfigurationBuilder().Build());
        var databaseName = Guid.NewGuid().ToString();
        services.AddDbContext<CarServiceDbContext>(options => options.UseInMemoryDatabase(databaseName));
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        await using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        await using var scope = provider.CreateAsyncScope();
        var tenantId = Guid.NewGuid();
        Assert.True(scope.ServiceProvider.GetRequiredService<CurrentUser>().TrySetRequestTenant(tenantId));
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var command = new CreateClaimCommand(Guid.NewGuid(), AccountOwnerTypeEnum.Customer, 25, DateTime.UtcNow, null);

        await Assert.ThrowsAsync<ValidationException>(() => mediator.Send(command with { Claim = 0 }));
        var response = await mediator.Send(command);

        Assert.True(response.Succeeded);
        Assert.NotNull(response.Data);
        Assert.Equal(tenantId, response.Data.TenantId);
        Assert.Single(scope.ServiceProvider.GetRequiredService<IUnitOfWork>().AccountTransactions.GetAll());

        await using var otherScope = provider.CreateAsyncScope();
        Assert.True(otherScope.ServiceProvider.GetRequiredService<CurrentUser>().TrySetRequestTenant(Guid.NewGuid()));
        Assert.Empty(otherScope.ServiceProvider.GetRequiredService<IUnitOfWork>().AccountTransactions.GetAll());
    }
}
