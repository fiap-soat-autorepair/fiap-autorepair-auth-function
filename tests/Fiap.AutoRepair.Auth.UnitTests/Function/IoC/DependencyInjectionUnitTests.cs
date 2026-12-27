using Fiap.AutoRepair.Auth.Application.IoC;
using Fiap.AutoRepair.Auth.Function.Functions.Auth;
using Fiap.AutoRepair.Auth.Function.IoC;
using Fiap.AutoRepair.Auth.Infrastructure.IoC;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Fiap.AutoRepair.Auth.UnitTests.Function.IoC;

public class DependencyInjectionUnitTests
{
    private static IConfiguration CreateConfiguration(string? connectionString) => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = connectionString,
            ["Jwt:SecretKey"] = "unit-tests-secret-key-with-at-least-32-chars"
        })
        .Build();

    [Fact(DisplayName = "AddFunction >> Should resolve every function dependency >> When all layers are registered")]
    public void AddFunction_ShouldResolveEveryFunctionDependency_WhenAllLayersAreRegistered()
    {
        // Arrange
        var configuration = CreateConfiguration("Server=localhost;Database=Test;");
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(configuration);
        services.AddApplication().AddInfrastructure(configuration).AddFunction();

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true
        });
        using var scope = provider.CreateScope();

        // Act
        var function = ActivatorUtilities.CreateInstance<AuthenticateCustomerFunction>(scope.ServiceProvider);

        // Assert
        function.Should().NotBeNull();
    }

    [Fact(DisplayName = "AddInfrastructure >> Should fail at startup >> When connection string is missing")]
    public void AddInfrastructure_ShouldFailAtStartup_WhenConnectionStringIsMissing()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var act = () => services.AddInfrastructure(CreateConfiguration(null));

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("Connection string 'DefaultConnection' is not configured.");
    }
}
