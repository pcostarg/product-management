using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ProductManagement.Infrastructure.Persistence;
using ProductManagement.Infrastructure.Persistence.Interceptors;
using ProductManagement.Infrastructure.Persistence.Seeding;

namespace ProductManagement.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        string? connectionString = configuration.GetConnectionString(AppDbContext.ConnectionStringName);

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"Connection string '{AppDbContext.ConnectionStringName}' is missing or empty. " +
                "Configure it via 'dotnet user-secrets' (Visual Studio: Manage User Secrets) or the " +
                $"'ConnectionStrings__{AppDbContext.ConnectionStringName}' environment variable.");
        }

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<AuditableEntityInterceptor>();

        services.AddDbContext<AppDbContext>((serviceProvider, options) =>
        {
            AuditableEntityInterceptor interceptor =
                serviceProvider.GetRequiredService<AuditableEntityInterceptor>();

            options.UseSqlServer(
                    connectionString,
                    sqlOptions => sqlOptions.EnableRetryOnFailure(maxRetryCount: 3))
                .AddInterceptors(interceptor);
        });

        services.AddScoped<IApplicationDbContext>(
            serviceProvider => serviceProvider.GetRequiredService<AppDbContext>());

        services.AddScoped<IDatabaseSeeder, DatabaseSeeder>();

        return services;
    }
}
