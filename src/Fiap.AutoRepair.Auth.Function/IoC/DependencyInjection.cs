using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;

namespace Fiap.AutoRepair.Auth.Function.IoC;

[ExcludeFromCodeCoverage]
public static class DependencyInjection
{
    public static IServiceCollection AddFunction(this IServiceCollection services)
    {
        return services;
    }
}
