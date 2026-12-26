using Fiap.AutoRepair.Auth.Application.Commons;
using FluentAssertions;
using Xunit;

namespace Fiap.AutoRepair.Auth.UnitTests.Application.Commons;

public class StringExtensionsUnitTests
{
    [Theory(DisplayName = "IsValidCpf >> Should return true >> When CPF has 11 digits and valid check digits")]
    [InlineData("52998224725")]
    [InlineData("11144477735")]
    public void IsValidCpf_ShouldReturnTrue_WhenCpfHas11DigitsAndValidCheckDigits(string cpf)
    {
        // Act
        var result = cpf.IsValidCpf();

        // Assert
        result.Should().BeTrue();
    }

    [Theory(DisplayName = "IsValidCpf >> Should return false >> When CPF is malformed or has invalid check digits")]
    [InlineData("52998224724")]
    [InlineData("11111111111")]
    [InlineData("529.982.247-25")]
    [InlineData("5299822472")]
    [InlineData("529982247250")]
    [InlineData("11222333000181")]
    [InlineData("")]
    public void IsValidCpf_ShouldReturnFalse_WhenCpfIsMalformedOrHasInvalidCheckDigits(string cpf)
    {
        // Act
        var result = cpf.IsValidCpf();

        // Assert
        result.Should().BeFalse();
    }
}
