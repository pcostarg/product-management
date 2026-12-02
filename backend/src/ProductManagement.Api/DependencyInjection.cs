using System.Reflection;
using FluentValidation;
using ProductManagement.Api.Abstractions;
using ProductManagement.Api.Extensions;
using ProductManagement.Api.Middleware;
using ProductManagement.Infrastructure.Persistence;

namespace ProductManagement.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddApiServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        Assembly apiAssembly = typeof(DependencyInjection).Assembly;

        services.AddOpenApi();
        services.AddProblemDetails();
        services.AddExceptionHandler<GlobalExceptionHandler>();

        services.AddValidatorsFromAssembly(apiAssembly, includeInternalTypes: true);
        services.AddHandlersFromAssembly(apiAssembly);
        services.AddEndpoints(apiAssembly);

        string[] allowedOrigins = configuration
            .GetSection(ApiConstants.AllowedOriginsConfigSection)
            .Get<string[]>() is { Length: > 0 } configuredOrigins
            ? configuredOrigins
            : [ApiConstants.DefaultFrontendOrigin];

        services.AddCors(options =>
        {
            options.AddPolicy(ApiConstants.CorsPolicyName, policy =>
            {
                policy.WithOrigins(allowedOrigins)
                    .AllowAnyHeader()
                    .AllowAnyMethod();
            });
        });

        services.AddHealthChecks()
            .AddDbContextCheck<AppDbContext>();

        return services;
    }

    private static IServiceCollection AddHandlersFromAssembly(
        this IServiceCollection services,
        Assembly assembly)
    {
        Type[] handlerInterfaces =
        [
            typeof(ICommandHandler<>),
            typeof(ICommandHandler<,>),
            typeof(IQueryHandler<,>)
        ];

        IEnumerable<(Type ServiceType, Type ImplementationType)> registrations = assembly
            .DefinedTypes
            .Where(type => type is { IsAbstract: false, IsInterface: false })
            .SelectMany(type => type.GetInterfaces()
                .Where(iface => iface.IsGenericType &&
                                handlerInterfaces.Contains(iface.GetGenericTypeDefinition()))
                .Select(iface => (ServiceType: iface, ImplementationType: (Type)type)));

        foreach ((Type serviceType, Type implementationType) in registrations)
        {
            services.AddScoped(serviceType, implementationType);
        }

        return services;
    }
}
