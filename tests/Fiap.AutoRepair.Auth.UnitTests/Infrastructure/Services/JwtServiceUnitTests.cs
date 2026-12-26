using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Fiap.AutoRepair.Auth.Domain.Entities;
using Fiap.AutoRepair.Auth.Infrastructure.Services;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace Fiap.AutoRepair.Auth.UnitTests.Infrastructure.Services;

public class JwtServiceUnitTests
{
    private const string SECRET_KEY = "unit-tests-secret-key-with-at-least-32-chars";
    private const string ISSUER = "Fiap.Workshop";
    private const string AUDIENCE = "Fiap.Workshop";

    private static JwtService CreateService(string? expirationInMinutes = "15")
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:SecretKey"] = SECRET_KEY,
                ["Jwt:Issuer"] = ISSUER,
                ["Jwt:Audience"] = AUDIENCE,
                ["Jwt:ExpirationInMinutes"] = expirationInMinutes
            })
            .Build();

        return new JwtService(configuration);
    }

    private static TokenValidationParameters CreateValidationParameters(string secretKey = SECRET_KEY) => new()
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = ISSUER,
        ValidAudience = AUDIENCE,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey))
    };

    private static Customer CreateCustomer() => new(Guid.NewGuid(), "52998224725", isActive: true);

    [Fact(DisplayName = "GenerateToken >> Should emit the claims the API expects >> When token is read with the API's inbound claim mapping")]
    public void GenerateToken_ShouldEmitTheClaimsTheApiExpects_WhenTokenIsReadWithTheApisInboundClaimMapping()
    {
        // Arrange
        var service = CreateService();
        var customer = CreateCustomer();

        // Act
        var token = service.GenerateToken(customer);
        var principal = new JwtSecurityTokenHandler().ValidateToken(token, CreateValidationParameters(), out _);

        // Assert
        principal.FindFirstValue(ClaimTypes.NameIdentifier).Should().Be(customer.Id.ToString());
        principal.FindFirstValue("customer_id").Should().Be(customer.Id.ToString());
        principal.IsInRole("Customer").Should().BeTrue();
    }

    [Fact(DisplayName = "GenerateToken >> Should use the raw claim names >> When token is decoded")]
    public void GenerateToken_ShouldUseTheRawClaimNames_WhenTokenIsDecoded()
    {
        // Arrange
        var service = CreateService();
        var customer = CreateCustomer();

        // Act
        var token = new JwtSecurityTokenHandler().ReadJwtToken(service.GenerateToken(customer));

        // Assert
        token.Claims.Should().Contain(claim => claim.Type == "sub" && claim.Value == customer.Id.ToString());
        token.Claims.Should().Contain(claim => claim.Type == "customer_id" && claim.Value == customer.Id.ToString());
        token.Claims.Should().Contain(claim => claim.Type == "role" && claim.Value == "Customer");
        token.Issuer.Should().Be(ISSUER);
        token.Audiences.Should().ContainSingle().Which.Should().Be(AUDIENCE);
    }

    [Theory(DisplayName = "GenerateToken >> Should expire in the configured minutes >> When expiration is set")]
    [InlineData("15", 15)]
    [InlineData("5", 5)]
    public void GenerateToken_ShouldExpireInTheConfiguredMinutes_WhenExpirationIsSet(string configured, int expectedMinutes)
    {
        // Arrange
        var service = CreateService(configured);

        // Act
        var token = new JwtSecurityTokenHandler().ReadJwtToken(service.GenerateToken(CreateCustomer()));

        // Assert
        token.ValidTo.Should().BeCloseTo(DateTime.UtcNow.AddMinutes(expectedMinutes), TimeSpan.FromSeconds(10));
    }

    [Theory(DisplayName = "GenerateToken >> Should expire in 15 minutes >> When expiration is missing or invalid")]
    [InlineData(null)]
    [InlineData("abc")]
    public void GenerateToken_ShouldExpireIn15Minutes_WhenExpirationIsMissingOrInvalid(string? configured)
    {
        // Arrange
        var service = CreateService(configured);

        // Act
        var token = new JwtSecurityTokenHandler().ReadJwtToken(service.GenerateToken(CreateCustomer()));

        // Assert
        token.ValidTo.Should().BeCloseTo(DateTime.UtcNow.AddMinutes(15), TimeSpan.FromSeconds(10));
    }

    [Fact(DisplayName = "GenerateToken >> Should be rejected >> When validated with another key")]
    public void GenerateToken_ShouldBeRejected_WhenValidatedWithAnotherKey()
    {
        // Arrange
        var service = CreateService();
        var token = service.GenerateToken(CreateCustomer());

        // Act
        var act = () => new JwtSecurityTokenHandler().ValidateToken(
            token,
            CreateValidationParameters("another-secret-key-with-at-least-32-chars"),
            out _);

        // Assert
        act.Should().Throw<SecurityTokenInvalidSignatureException>();
    }
}
