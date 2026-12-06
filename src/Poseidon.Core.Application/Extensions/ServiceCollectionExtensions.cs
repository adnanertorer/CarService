using Microsoft.Extensions.DependencyInjection;
using Poseidon.Core.Application.Contracts;
using System.Reflection;

namespace Poseidon.Core.Application.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddPoseidonApplication(this IServiceCollection services, params Assembly[] assemblies)
    {
        services.AddSingleton<IMediator, Mediator>();

        var allTypes = assemblies.Distinct().SelectMany(a => a.GetTypes())
            .Where(t => t.IsClass && !t.IsAbstract);

        foreach (var type in allTypes)
        {
            foreach (var handlerInterface in type.GetInterfaces())
            {
                if (!handlerInterface.IsGenericType) continue;

                var definition = handlerInterface.GetGenericTypeDefinition();

                if (definition != typeof(IRequestHandler<,>) &&
                    definition != typeof(IPipelineBehavior<,>))
                    continue;

                if (!handlerInterface.ContainsGenericParameters)
                {
                    if (!type.ContainsGenericParameters)
                        services.AddScoped(handlerInterface, type);
                }
                else if (handlerInterface.GetGenericArguments().SequenceEqual(type.GetGenericArguments()))
                {
                    services.AddScoped(definition, type);
                }
            }
        }

        return services;
    }
}
