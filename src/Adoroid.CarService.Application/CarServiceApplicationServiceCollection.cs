using Adoroid.CarService.Application.Features.AccountTransactions.Commands.Create;
using Adoroid.CarService.Application.Features.AccountTransactions.Commands.Create.Validators;
using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Application.Features.Users.Queries.Login;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Poseidon.Core.Application.Extensions;
using Poseidon.Core.Application.Pipelines.Validations;
using Poseidon.Core.Contracts.Auth;
using Poseidon.Core.Contracts.Tenancy;

namespace Adoroid.CarService.Application;

public static class CarServiceApplicationServiceCollection
{
    public static IServiceCollection AddCarServiceApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<CurrentUser>();
        services.AddScoped<ICurrentUser>(provider => provider.GetRequiredService<CurrentUser>());
        services.AddScoped<ICurrentUserProvider<Guid>>(provider => provider.GetRequiredService<CurrentUser>());
        services.AddScoped<ICurrentTenantProvider<Guid>>(provider => provider.GetRequiredService<CurrentUser>());
        services.AddPoseidonApplication(typeof(UserLoginQueryHandler).Assembly, typeof(RequestValidationBehavior<,>).Assembly);
        services.AddScoped<IValidator<CreateClaimCommand>, CreateClaimCommandValidator>();

        return services;
    }
}
