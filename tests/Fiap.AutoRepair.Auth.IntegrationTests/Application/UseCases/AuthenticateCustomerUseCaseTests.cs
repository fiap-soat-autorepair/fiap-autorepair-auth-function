using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Fiap.AutoRepair.Auth.Application.Commons;
using Fiap.AutoRepair.Auth.Application.DTOs.Customers;
using Fiap.AutoRepair.Auth.Application.Interfaces.UseCases;
using Fiap.AutoRepair.Auth.Application.UseCases.Customers.AuthenticateCustomer.Boundaries;
using Fiap.AutoRepair.Auth.IntegrationTests.Fixtures;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace Fiap.AutoRepair.Auth.IntegrationTests.Application.UseCases;

[Collection("Integration")]
public sealed class AuthenticateCustomerUseCaseTests(DatabaseFixture fixture)
{
    private async Task<Output> HandleAsync(string cpf)
    {
        using var scope = fixture.Services.CreateScope();
        var useCase = scope.ServiceProvider.GetRequiredService<IAuthenticateCustomerUseCase>();
        return await useCase.Handle(new AuthenticateCustomerInput(Guid.NewGuid(), cpf), CancellationToken.None);
    }

    [Fact(DisplayName = "AuthenticateCustomer >> Should issue a token for the customer >> When customer is active")]
    public async Task AuthenticateCustomer_ShouldIssueATokenForTheCustomer_WhenCustomerIsActive()
    {
        // Arrange
        var id = Guid.NewGuid();
        var cpf = TestData.Cpf();
        await fixture.InsertCustomerAsync(id, cpf, isActive: true);

        // Act
        var result = await HandleAsync(cpf);

        // Assert
        result.IsValid.Should().BeTrue();
        var token = result.GetResult<AuthenticateCustomerResponse>()!.AccessToken;

        var principal = new JwtSecurityTokenHandler().ValidateToken(token, new TokenValidationParameters
        {
            ValidIssuer = DatabaseFixture.JwtIssuer,
            ValidAudience = DatabaseFixture.JwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(DatabaseFixture.JwtSecretKey))
        }, out _);

        principal.FindFirst("customer_id")?.Value.Should().Be(id.ToString());
        principal.IsInRole("Customer").Should().BeTrue();
    }

    [Fact(DisplayName = "AuthenticateCustomer >> Should Fail >> When customer is inactive")]
    public async Task AuthenticateCustomer_ShouldFail_WhenCustomerIsInactive()
    {
        // Arrange
        var cpf = TestData.Cpf();
        await fixture.InsertCustomerAsync(Guid.NewGuid(), cpf, isActive: false);

        // Act
        var result = await HandleAsync(cpf);

        // Assert
        result.IsValid.Should().BeFalse();
        result.ErrorMessages.Should().ContainSingle().Which.Should().Be("Unable to authenticate customer");
    }

    [Fact(DisplayName = "AuthenticateCustomer >> Should Fail >> When customer does not exist")]
    public async Task AuthenticateCustomer_ShouldFail_WhenCustomerDoesNotExist()
    {
        // Act
        var result = await HandleAsync(TestData.Cpf());

        // Assert
        result.IsValid.Should().BeFalse();
        result.ErrorMessages.Should().ContainSingle().Which.Should().Be("Unable to authenticate customer");
    }
}
