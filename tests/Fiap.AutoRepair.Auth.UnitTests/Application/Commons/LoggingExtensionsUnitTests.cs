using Fiap.AutoRepair.Auth.Application.Commons;
using FluentAssertions;
using Xunit;

namespace Fiap.AutoRepair.Auth.UnitTests.Application.Commons;

public class LoggingExtensionsUnitTests
{
    [Fact]
    public void Should_keep_only_the_last_two_digits_of_cpf()
    {
        "52998224725".MaskCpf().Should().Be("***25");
    }

    [Theory]
    [InlineData("")]
    [InlineData("1")]
    [InlineData("12")]
    public void Should_fully_mask_short_values(string value)
    {
        value.MaskCpf().Should().Be("***");
    }

    [Fact]
    public void Should_strip_line_breaks_before_masking()
    {
        "5299822\r\n4725".MaskCpf().Should().Be("***25");
    }
}
