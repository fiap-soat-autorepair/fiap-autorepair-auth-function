using System.Diagnostics.CodeAnalysis;
using Fiap.AutoRepair.Auth.Application.Interfaces.Repositories;
using Fiap.AutoRepair.Auth.Application.Interfaces.Services;
using Fiap.AutoRepair.Auth.Infrastructure.Repositories;
using Fiap.AutoRepair.Auth.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Fiap.AutoRepair.Auth.Infrastructure.IoC;

[ExcludeFromCodeCoverage]
public static class DependencyInjection
{
    public const string MeterName = "Fiap.AutoRepair.Auth";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

        services.AddScoped<ICustomerRepository>(_ => new CustomerRepository(connectionString));
        services.AddSingleton<IJwtService, JwtService>();
        services.AddMetrics();
        services.AddSingleton<IAuthMetrics, AuthMetrics>();

        return services;
    }
}
