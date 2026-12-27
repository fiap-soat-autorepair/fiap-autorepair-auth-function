using System.Diagnostics.CodeAnalysis;
using Fiap.AutoRepair.Auth.Application.Interfaces.UseCases;
using Fiap.AutoRepair.Auth.Application.UseCases.Customers.AuthenticateCustomer;
using Microsoft.Extensions.DependencyInjection;

namespace Fiap.AutoRepair.Auth.Application.IoC;

[ExcludeFromCodeCoverage]
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAuthenticateCustomerUseCase, AuthenticateCustomerUseCase>();

        return services;
    }
}
