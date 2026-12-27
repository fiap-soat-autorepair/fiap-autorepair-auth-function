using Fiap.AutoRepair.Auth.Application.Commons;
using FluentAssertions;
using Xunit;

namespace Fiap.AutoRepair.Auth.UnitTests.Application.Commons;

public class LoggingExtensionsUnitTests
{
    [Fact(DisplayName = "MaskCpf >> Should keep only the last two digits >> When CPF is complete")]
    public void MaskCpf_ShouldKeepOnlyTheLastTwoDigits_WhenCpfIsComplete()
    {
        // Act
        var result = "52998224725".MaskCpf();

        // Assert
        result.Should().Be("***25");
    }

    [Theory(DisplayName = "MaskCpf >> Should mask everything >> When value has two characters or less")]
    [InlineData("")]
    [InlineData("1")]
    [InlineData("12")]
    public void MaskCpf_ShouldMaskEverything_WhenValueHasTwoCharactersOrLess(string value)
    {
        // Act
        var result = value.MaskCpf();

        // Assert
        result.Should().Be("***");
    }

    [Fact(DisplayName = "MaskCpf >> Should strip line breaks before masking >> When value contains CR or LF")]
    public void MaskCpf_ShouldStripLineBreaksBeforeMasking_WhenValueContainsCrOrLf()
    {
        // Act
        var result = "5299822\r\n4725".MaskCpf();

        // Assert
        result.Should().Be("***25");
    }
}
