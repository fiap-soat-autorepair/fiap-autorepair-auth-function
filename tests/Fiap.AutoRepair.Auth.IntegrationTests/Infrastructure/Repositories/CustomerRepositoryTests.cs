using Fiap.AutoRepair.Auth.Application.Interfaces.Repositories;
using Fiap.AutoRepair.Auth.IntegrationTests.Fixtures;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Fiap.AutoRepair.Auth.IntegrationTests.Infrastructure.Repositories;

[Collection("Integration")]
public sealed class CustomerRepositoryTests(DatabaseFixture fixture)
{
    private async Task<T> WithRepositoryAsync<T>(Func<ICustomerRepository, Task<T>> action)
    {
        using var scope = fixture.Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<ICustomerRepository>());
    }

    [Theory(DisplayName = "CustomerRepository >> Should return id, document and status >> When document exists")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CustomerRepository_ShouldReturnIdDocumentAndStatus_WhenDocumentExists(bool isActive)
    {
        // Arrange
        var id = Guid.NewGuid();
        var cpf = TestData.Cpf();
        await fixture.InsertCustomerAsync(id, cpf, isActive);

        // Act
        var customer = await WithRepositoryAsync(repo => repo.GetByDocumentAsync(cpf, CancellationToken.None));

        // Assert
        customer.Should().NotBeNull();
        customer!.Id.Should().Be(id);
        customer.Document.Should().Be(cpf);
        customer.IsActive.Should().Be(isActive);
    }

    [Fact(DisplayName = "CustomerRepository >> Should return null >> When document does not exist")]
    public async Task CustomerRepository_ShouldReturnNull_WhenDocumentDoesNotExist()
    {
        // Act
        var customer = await WithRepositoryAsync(repo => repo.GetByDocumentAsync(TestData.Cpf(), CancellationToken.None));

        // Assert
        customer.Should().BeNull();
    }

    [Fact(DisplayName = "CustomerRepository >> Should match the whole document >> When another document starts with the same digits")]
    public async Task CustomerRepository_ShouldMatchTheWholeDocument_WhenAnotherDocumentStartsWithTheSameDigits()
    {
        // Arrange
        var cpf = TestData.Cpf();
        await fixture.InsertCustomerAsync(Guid.NewGuid(), cpf + "000", isActive: true);

        // Act
        var customer = await WithRepositoryAsync(repo => repo.GetByDocumentAsync(cpf, CancellationToken.None));

        // Assert
        customer.Should().BeNull();
    }

    [Fact(DisplayName = "CustomerRepository >> Should treat the document as a value >> When it contains SQL")]
    public async Task CustomerRepository_ShouldTreatTheDocumentAsAValue_WhenItContainsSql()
    {
        // Arrange
        await fixture.InsertCustomerAsync(Guid.NewGuid(), TestData.Cpf(), isActive: true);

        // Act
        var customer = await WithRepositoryAsync(repo => repo.GetByDocumentAsync("' OR 1=1 --", CancellationToken.None));

        // Assert
        customer.Should().BeNull();
    }
}
