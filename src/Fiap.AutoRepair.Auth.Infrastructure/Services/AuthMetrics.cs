using System.Diagnostics.Metrics;
using Fiap.AutoRepair.Auth.Application.Interfaces.Services;
using Fiap.AutoRepair.Auth.Infrastructure.IoC;

namespace Fiap.AutoRepair.Auth.Infrastructure.Services;

internal sealed class AuthMetrics : IAuthMetrics
{
    private const string Success = "success";

    private readonly Counter<long> _authentications;

    public AuthMetrics(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create(DependencyInjection.MeterName);

        _authentications = meter.CreateCounter<long>(
            "auth.customer.authentications",
            unit: "{authentication}",
            description: "Customer authentication attempts by CPF, by result.");
    }

    public void CustomerAuthenticated() =>
        _authentications.Add(1, new KeyValuePair<string, object?>("result", Success));

    public void CustomerAuthenticationFailed(string reason) =>
        _authentications.Add(1, new KeyValuePair<string, object?>("result", reason));
}
