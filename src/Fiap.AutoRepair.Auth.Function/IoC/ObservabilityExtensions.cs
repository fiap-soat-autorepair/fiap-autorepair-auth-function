using System.Diagnostics.CodeAnalysis;
using Microsoft.Azure.Functions.Worker.OpenTelemetry;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using InfrastructureDependencyInjection = Fiap.AutoRepair.Auth.Infrastructure.IoC.DependencyInjection;

namespace Fiap.AutoRepair.Auth.Function.IoC;

[ExcludeFromCodeCoverage]
public static class ObservabilityExtensions
{
    public const string OtlpEndpointKey = "OTEL_EXPORTER_OTLP_ENDPOINT";

    private const string DefaultServiceName = "fiap-autorepair-auth-function";

    public static bool IsOtlpExportEnabled(this IConfiguration configuration) =>
        !string.IsNullOrWhiteSpace(configuration[OtlpEndpointKey]);

    public static IServiceCollection AddObservability(this IServiceCollection services, IConfiguration configuration)
    {
        var builder = services.AddOpenTelemetry()
            .UseFunctionsWorkerDefaults()
            .ConfigureResource(resource => resource.AddService(configuration["OTEL_SERVICE_NAME"] ?? DefaultServiceName))
            .WithTracing(tracing => tracing.AddSqlClientInstrumentation())
            .WithMetrics(metrics => metrics.AddMeter(InfrastructureDependencyInjection.MeterName));

        if (configuration.IsOtlpExportEnabled())
            builder.UseOtlpExporter();

        return services;
    }
}
