using Fiap.AutoRepair.Auth.Application.Commons;
using FluentAssertions;
using Xunit;

namespace Fiap.AutoRepair.Auth.UnitTests.Application.Commons;

public class StringExtensionsUnitTests
{
    [Theory]
    [InlineData("52998224725")]
    [InlineData("11144477735")]
    public void Should_accept_valid_cpf(string cpf)
    {
        cpf.IsValidCpf().Should().BeTrue();
    }

    [Theory]
    [InlineData("52998224724")]
    [InlineData("11111111111")]
    [InlineData("529.982.247-25")]
    [InlineData("5299822472")]
    [InlineData("529982247250")]
    [InlineData("11222333000181")]
    [InlineData("")]
    public void Should_reject_invalid_cpf(string cpf)
    {
        cpf.IsValidCpf().Should().BeFalse();
    }
}
