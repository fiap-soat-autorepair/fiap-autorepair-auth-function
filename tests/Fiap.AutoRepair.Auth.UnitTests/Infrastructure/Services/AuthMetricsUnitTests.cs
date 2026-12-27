using System.Diagnostics.Metrics;
using Fiap.AutoRepair.Auth.Application.Commons;
using Fiap.AutoRepair.Auth.Application.Interfaces.Services;
using Fiap.AutoRepair.Auth.Infrastructure.IoC;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using InfrastructureDependencyInjection = Fiap.AutoRepair.Auth.Infrastructure.IoC.DependencyInjection;

namespace Fiap.AutoRepair.Auth.UnitTests.Infrastructure.Services;

public sealed class AuthMetricsUnitTests : IDisposable
{
    private const string InstrumentName = "auth.customer.authentications";

    private readonly ServiceProvider _provider;
    private readonly MeterListener _listener = new();
    private readonly List<(string Instrument, long Value, Dictionary<string, object?> Tags)> _measurements = [];

    public AuthMetricsUnitTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Server=localhost;Database=Test;"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddInfrastructure(configuration);
        _provider = services.BuildServiceProvider();

        _listener.InstrumentPublished = (instrument, listener) =>
        {
            if (instrument.Meter.Name == InfrastructureDependencyInjection.MeterName)
                listener.EnableMeasurementEvents(instrument);
        };
        _listener.SetMeasurementEventCallback<long>((instrument, value, tags, _) =>
            _measurements.Add((instrument.Name, value, tags.ToArray().ToDictionary(tag => tag.Key, tag => tag.Value))));
        _listener.Start();
    }

    private IAuthMetrics Metrics => _provider.GetRequiredService<IAuthMetrics>();

    public void Dispose()
    {
        _listener.Dispose();
        _provider.Dispose();
    }

    [Fact(DisplayName = "AuthMetrics >> Should count a successful authentication >> When CustomerAuthenticated is called")]
    public void AuthMetrics_ShouldCountASuccessfulAuthentication_WhenCustomerAuthenticatedIsCalled()
    {
        // Act
        Metrics.CustomerAuthenticated();

        // Assert
        var measurement = _measurements.Should().ContainSingle().Subject;
        measurement.Instrument.Should().Be(InstrumentName);
        measurement.Value.Should().Be(1);
        measurement.Tags.Should().Equal(new Dictionary<string, object?> { ["result"] = "success" });
    }

    [Theory(DisplayName = "AuthMetrics >> Should count a failed authentication with its reason >> When CustomerAuthenticationFailed is called")]
    [InlineData(AuthFailureReasons.CustomerNotFound)]
    [InlineData(AuthFailureReasons.CustomerInactive)]
    public void AuthMetrics_ShouldCountAFailedAuthenticationWithItsReason_WhenCustomerAuthenticationFailedIsCalled(string reason)
    {
        // Act
        Metrics.CustomerAuthenticationFailed(reason);

        // Assert
        var measurement = _measurements.Should().ContainSingle().Subject;
        measurement.Instrument.Should().Be(InstrumentName);
        measurement.Value.Should().Be(1);
        measurement.Tags.Should().Equal(new Dictionary<string, object?> { ["result"] = reason });
    }
}
