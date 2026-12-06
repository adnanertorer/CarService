using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Application.Common.Abstractions.Caching;
using Adoroid.CarService.Infrastructure.Auth;
using Adoroid.CarService.Infrastructure.Auth.MobileUser;
using Adoroid.CarService.Infrastructure.Caching;
using Adoroid.CarService.Infrastructure.Mail;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace Adoroid.CarService.Infrastructure;

public static class CarServiceInsfrastructureServiceCollection
{
    public static IServiceCollection AddCarServiceInsfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IAesEncryptionHelper, AesEncryptionHelper>();
        services.AddScoped<ITokenHandler, TokenHandler>();
        services.AddScoped<IMobileUserTokenHandler, MobileUserTokenHandler>();
        services.AddScoped<IMailSender, MailSender>();
        services.Configure<MailConfig>(configuration.GetSection("MailConfig"));

        services.AddSingleton<IConnectionMultiplexer>(sp =>
           ConnectionMultiplexer.Connect(configuration.GetConnectionString("RedisConnectionString")!));
        
        services.AddScoped<ICacheService, RedisCacheService>();
        return services;
    }
}
