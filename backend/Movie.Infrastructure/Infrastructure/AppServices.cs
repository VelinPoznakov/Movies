using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Movie.Data.Repositories;
using Movie.Data.Repositories.Interfaces;
using Movie.Data.Seed;

namespace Movie.Infrastructure.Infrastructure;

public static class AppServices
{
    public static void StartupSeeders(this IServiceCollection services)
    {
        services.AddScoped<IIdentitySeeder, IdentitySeeder>();
    }
    
    public static void AddServices(this IServiceCollection services, Type interfaceType, Type implementationType)
        => AddScoped(services, interfaceType, implementationType);

    public static void AddRepositories(this IServiceCollection services)
        => AddScoped(services, typeof(IBaseRepository<>), typeof(BaseRepository<>));
    
    public static void AddBackgroundServices(this IServiceCollection services, Type jobInterfaceType, Type schedulerType)
    {
        IEnumerable<Type> jobTypes = jobInterfaceType.Assembly
            .GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && t.IsAssignableTo(jobInterfaceType));

        foreach (Type jobType in jobTypes)
        {
            services.AddScoped(jobType);
            services.AddSingleton(typeof(IHostedService), schedulerType.MakeGenericType(jobType));
        }
    }
    
    public static void AddFilters(this MvcOptions options, Assembly assembly)
    {
        IEnumerable<Type> filterTypes = assembly
            .GetTypes()
            .Where(t => t.IsClass
                        && !t.IsAbstract
                        && t.IsAssignableTo(typeof(IFilterMetadata))
                        && !t.IsAssignableTo(typeof(Attribute)));

        foreach (Type filterType in filterTypes)
        {
            options.Filters.Add(filterType);
        }
    }

    private static void AddScoped(IServiceCollection services, Type interfaceType, Type implementationType)
    {
        string interfacesNamespace = interfaceType.Namespace!;
        string implementationNamespace = implementationType.Namespace!;

        Type[] implementationTypes = implementationType.Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && t.Namespace == implementationNamespace)
            .ToArray();

        IEnumerable<Type> interfaceTypes = interfaceType.Assembly.GetTypes()
            .Where(t => t.IsInterface && t.Namespace == interfacesNamespace);

        foreach (Type foundInterfaceType in interfaceTypes)
        {
            Type implementation = implementationTypes
                                      .FirstOrDefault(t => "I" + t.Name == foundInterfaceType.Name && Implements(t, foundInterfaceType))
                                  ?? throw new InvalidOperationException(
                                      $"Missing implementation for {foundInterfaceType.FullName}");

            services.AddScoped(foundInterfaceType, implementation);
        }
    }
    
    private static bool Implements(Type impl, Type contract) =>
        contract.IsGenericTypeDefinition
            ? impl.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == contract)
            : contract.IsAssignableFrom(impl);
}