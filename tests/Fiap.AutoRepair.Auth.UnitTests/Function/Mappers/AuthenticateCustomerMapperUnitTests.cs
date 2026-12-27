using Fiap.AutoRepair.Auth.Function.Mappers;
using Fiap.AutoRepair.Auth.Function.Requests.Auth;
using FluentAssertions;
using Xunit;

namespace Fiap.AutoRepair.Auth.UnitTests.Function.Mappers;

public class AuthenticateCustomerMapperUnitTests
{
    [Fact(DisplayName = "MapToInput >> Should copy correlation id and CPF >> When request is mapped")]
    public void MapToInput_ShouldCopyCorrelationIdAndCpf_WhenRequestIsMapped()
    {
        // Arrange
        var request = new AuthenticateCustomerRequest(Guid.NewGuid(), "52998224725");

        // Act
        var input = request.MapToInput();

        // Assert
        input.CorrelationId.Should().Be(request.CorrelationId);
        input.Cpf.Should().Be(request.Cpf);
    }
}
