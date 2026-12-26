using System.Diagnostics.CodeAnalysis;
using Fiap.AutoRepair.Auth.Function.Requests.Auth;
using Fiap.AutoRepair.Auth.Function.Validators.Auth;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Fiap.AutoRepair.Auth.Function.IoC;

[ExcludeFromCodeCoverage]
public static class DependencyInjection
{
    public static IServiceCollection AddFunction(this IServiceCollection services)
    {
        services.AddValidators();

        return services;
    }

    private static void AddValidators(this IServiceCollection services)
    {
        services.AddScoped<IValidator<AuthenticateCustomerRequest>, AuthenticateCustomerRequestValidator>();
    }
}
