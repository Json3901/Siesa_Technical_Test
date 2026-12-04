using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Siesa.Business.Application.Abstractions.Messaging;
using Siesa.Business.Application.Common.Behaviors;
using Siesa.Business.Application.Common.Dispatching;
using Siesa.Business.Application.Modules.Catalog.Contracts;
using Siesa.Business.Application.Modules.Catalog.Services;
using Siesa.Business.Application.Modules.Inventory.Contracts;
using Siesa.Business.Application.Modules.Inventory.Services;

namespace Siesa.Business.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the dispatcher, every handler and validator of this assembly and the pipeline behaviors.
    /// Behavior order matters: validation runs first, then the transaction wraps the handler.
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IDispatcher, Dispatcher>();
        services.AddRequestHandlers(assembly);
        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);

        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(TransactionBehavior<,>));

        // Module services exposed as contracts to other modules
        services.AddScoped<ICatalogLookup, CatalogLookup>();
        services.AddScoped<IInventoryService, InventoryService>();

        return services;
    }

    /// <summary>
    /// Registers every concrete class implementing <see cref="IRequestHandler{TRequest,TResult}"/> in the assembly.
    /// </summary>
    public static IServiceCollection AddRequestHandlers(this IServiceCollection services, Assembly assembly)
    {
        var registrations = assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false })
            .SelectMany(type => type.GetInterfaces()
                .Where(contract => contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IRequestHandler<,>))
                .Select(contract => (Contract: contract, Implementation: type)));

        foreach (var (contract, implementation) in registrations)
        {
            services.AddScoped(contract, implementation);
        }

        return services;
    }
}
