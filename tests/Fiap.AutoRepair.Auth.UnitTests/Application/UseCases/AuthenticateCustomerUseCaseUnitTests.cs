using Fiap.AutoRepair.Auth.Application.Commons;
using Fiap.AutoRepair.Auth.Application.DTOs.Customers;
using Fiap.AutoRepair.Auth.Application.Interfaces.Repositories;
using Fiap.AutoRepair.Auth.Application.Interfaces.Services;
using Fiap.AutoRepair.Auth.Application.UseCases.Customers.AuthenticateCustomer;
using Fiap.AutoRepair.Auth.Application.UseCases.Customers.AuthenticateCustomer.Boundaries;
using Fiap.AutoRepair.Auth.Domain.Entities;
using Fiap.AutoRepair.Auth.UnitTests.Common;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace Fiap.AutoRepair.Auth.UnitTests.Application.UseCases;

public class AuthenticateCustomerUseCaseUnitTests : LoggerTestBase<AuthenticateCustomerUseCase>
{
    private const string CPF = "52998224725";

    private readonly Mock<ICustomerRepository> _customerRepositoryMock = new();
    private readonly Mock<IJwtService> _jwtServiceMock = new();
    private readonly Mock<IAuthMetrics> _metricsMock = new();
    private readonly AuthenticateCustomerUseCase _useCase;

    public AuthenticateCustomerUseCaseUnitTests()
    {
        _useCase = new(
            _customerRepositoryMock.Object,
            _jwtServiceMock.Object,
            _metricsMock.Object,
            LoggerMock.Object
        );
    }

    private static AuthenticateCustomerInput CreateInput() => new(Guid.NewGuid(), CPF);

    private void SetupCustomer(Customer? customer)
    {
        _customerRepositoryMock.Setup(x => x.GetByDocumentAsync(CPF, It.IsAny<CancellationToken>()))
            .ReturnsAsync(customer);
    }

    [Fact(DisplayName = "Handle >> Should Success >> When customer exists and is active")]
    public async Task Handle_ShouldSuccess_WhenCustomerExistsAndIsActive()
    {
        // Arrange
        var input = CreateInput();
        var customer = new Customer(Guid.NewGuid(), CPF, isActive: true);

        SetupCustomer(customer);

        _jwtServiceMock.Setup(x => x.GenerateToken(customer)).Returns("access-token");

        // Act
        var result = await _useCase.Handle(input, CancellationToken.None);

        // Assert
        result.IsValid.Should().BeTrue();
        result.ErrorMessages.Should().BeEmpty();
        result.Result.Should().Be(new AuthenticateCustomerResponse("access-token"));
        VerifyLog(LogLevel.Information, $"[{input.CorrelationId}] | Customer [{customer.Id}] authenticated.", Times.Once());
        _metricsMock.Verify(x => x.CustomerAuthenticated(), Times.Once);
        _metricsMock.Verify(x => x.CustomerAuthenticationFailed(It.IsAny<string>()), Times.Never);
    }

    [Fact(DisplayName = "Handle >> Should Fail >> When customer does not exist")]
    public async Task Handle_ShouldFail_WhenCustomerDoesNotExist()
    {
        // Arrange
        var input = CreateInput();

        SetupCustomer(null);

        // Act
        var result = await _useCase.Handle(input, CancellationToken.None);

        // Assert
        result.IsValid.Should().BeFalse();
        result.ErrorMessages.Should().ContainSingle().Which.Should().Be("Unable to authenticate customer");
        result.Result.Should().BeNull();
        _jwtServiceMock.Verify(x => x.GenerateToken(It.IsAny<Customer>()), Times.Never);
        VerifyLog(LogLevel.Warning, $"[{input.CorrelationId}] | Customer not found with CPF [***25].", Times.Once());
        _metricsMock.Verify(x => x.CustomerAuthenticationFailed(AuthFailureReasons.CustomerNotFound), Times.Once);
        _metricsMock.Verify(x => x.CustomerAuthenticated(), Times.Never);
    }

    [Fact(DisplayName = "Handle >> Should Fail >> When customer is inactive")]
    public async Task Handle_ShouldFail_WhenCustomerIsInactive()
    {
        // Arrange
        var input = CreateInput();
        var customer = new Customer(Guid.NewGuid(), CPF, isActive: false);

        SetupCustomer(customer);

        // Act
        var result = await _useCase.Handle(input, CancellationToken.None);

        // Assert
        result.IsValid.Should().BeFalse();
        result.ErrorMessages.Should().ContainSingle().Which.Should().Be("Unable to authenticate customer");
        result.Result.Should().BeNull();
        _jwtServiceMock.Verify(x => x.GenerateToken(It.IsAny<Customer>()), Times.Never);
        VerifyLog(LogLevel.Warning, $"[{input.CorrelationId}] | Customer [{customer.Id}] is inactive.", Times.Once());
        _metricsMock.Verify(x => x.CustomerAuthenticationFailed(AuthFailureReasons.CustomerInactive), Times.Once);
        _metricsMock.Verify(x => x.CustomerAuthenticated(), Times.Never);
    }

    [Fact(DisplayName = "Handle >> Should return the same error >> When customer does not exist or is inactive")]
    public async Task Handle_ShouldReturnTheSameError_WhenCustomerDoesNotExistOrIsInactive()
    {
        // Arrange
        SetupCustomer(null);
        var notFound = await _useCase.Handle(CreateInput(), CancellationToken.None);

        SetupCustomer(new Customer(Guid.NewGuid(), CPF, isActive: false));

        // Act
        var inactive = await _useCase.Handle(CreateInput(), CancellationToken.None);

        // Assert
        inactive.ErrorMessages.Should().Equal(notFound.ErrorMessages);
    }
}
