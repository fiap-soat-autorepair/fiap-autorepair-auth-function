using Fiap.AutoRepair.Auth.Function.Requests.Auth;
using Fiap.AutoRepair.Auth.Function.Validators.Auth;
using FluentValidation.TestHelper;
using Xunit;

namespace Fiap.AutoRepair.Auth.UnitTests.Function.Validators;

public class AuthenticateCustomerRequestValidatorUnitTests
{
    private readonly AuthenticateCustomerRequestValidator _validator = new();

    [Fact(DisplayName = "Validate >> Should pass >> When correlation id and CPF are valid")]
    public void Validate_ShouldPass_WhenCorrelationIdAndCpfAreValid()
    {
        // Act
        var result = _validator.TestValidate(new AuthenticateCustomerRequest(Guid.NewGuid(), "52998224725"));

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact(DisplayName = "Validate >> Should fail >> When correlation id is empty")]
    public void Validate_ShouldFail_WhenCorrelationIdIsEmpty()
    {
        // Act
        var result = _validator.TestValidate(new AuthenticateCustomerRequest(Guid.Empty, "52998224725"));

        // Assert
        result.ShouldHaveValidationErrorFor(request => request.CorrelationId);
    }

    [Theory(DisplayName = "Validate >> Should fail with a single error >> When CPF is missing")]
    [InlineData(null)]
    [InlineData("")]
    public void Validate_ShouldFailWithASingleError_WhenCpfIsMissing(string? cpf)
    {
        // Act
        var result = _validator.TestValidate(new AuthenticateCustomerRequest(Guid.NewGuid(), cpf!));

        // Assert
        result.ShouldHaveValidationErrorFor(request => request.Cpf).Only();
    }

    [Theory(DisplayName = "Validate >> Should fail with length message >> When CPF does not have 11 characters")]
    [InlineData("5299822472")]
    [InlineData("529.982.247-25")]
    public void Validate_ShouldFailWithLengthMessage_WhenCpfDoesNotHave11Characters(string cpf)
    {
        // Act
        var result = _validator.TestValidate(new AuthenticateCustomerRequest(Guid.NewGuid(), cpf));

        // Assert
        result.ShouldHaveValidationErrorFor(request => request.Cpf).WithErrorMessage("Should be 11").Only();
    }

    [Theory(DisplayName = "Validate >> Should fail with invalid CPF message >> When CPF has 11 characters but is not valid")]
    [InlineData("52998224724")]
    [InlineData("11111111111")]
    [InlineData("5299822472a")]
    public void Validate_ShouldFailWithInvalidCpfMessage_WhenCpfHas11CharactersButIsNotValid(string cpf)
    {
        // Act
        var result = _validator.TestValidate(new AuthenticateCustomerRequest(Guid.NewGuid(), cpf));

        // Assert
        result.ShouldHaveValidationErrorFor(request => request.Cpf).WithErrorMessage("Invalid CPF.").Only();
    }
}
