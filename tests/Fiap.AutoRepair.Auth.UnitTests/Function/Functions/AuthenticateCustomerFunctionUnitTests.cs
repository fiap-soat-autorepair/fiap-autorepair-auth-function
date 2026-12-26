using System.Text;
using Fiap.AutoRepair.Auth.Application.Commons;
using Fiap.AutoRepair.Auth.Application.DTOs.Customers;
using Fiap.AutoRepair.Auth.Application.Interfaces.UseCases;
using Fiap.AutoRepair.Auth.Application.UseCases.Customers.AuthenticateCustomer.Boundaries;
using Fiap.AutoRepair.Auth.Function.Functions.Auth;
using Fiap.AutoRepair.Auth.Function.Validators.Auth;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace Fiap.AutoRepair.Auth.UnitTests.Function.Functions;

public class AuthenticateCustomerFunctionUnitTests
{
    private const string CPF = "52998224725";

    private readonly Mock<IAuthenticateCustomerUseCase> _useCaseMock = new();
    private readonly AuthenticateCustomerFunction _function;

    public AuthenticateCustomerFunctionUnitTests()
    {
        _function = new(_useCaseMock.Object, new AuthenticateCustomerRequestValidator());
    }

    private static HttpRequest CreateRequest(string body, string contentType = "application/json")
    {
        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethods.Post;
        context.Request.ContentType = contentType;
        context.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(body));
        return context.Request;
    }

    private static string CreateBody(Guid correlationId, string cpf) =>
        $$"""{ "correlationId": "{{correlationId}}", "cpf": "{{cpf}}" }""";

    private void SetupUseCase(Output output)
    {
        _useCaseMock.Setup(x => x.Handle(It.IsAny<AuthenticateCustomerInput>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(output);
    }

    [Fact(DisplayName = "Run >> Should return 200 with the token >> When use case succeeds")]
    public async Task Run_ShouldReturn200WithTheToken_WhenUseCaseSucceeds()
    {
        // Arrange
        var correlationId = Guid.NewGuid();
        Output output = new();
        output.AddResult(new AuthenticateCustomerResponse("access-token"));
        SetupUseCase(output);

        // Act
        var result = await _function.Run(CreateRequest(CreateBody(correlationId, CPF)), CancellationToken.None);

        // Assert
        result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeSameAs(output);
        _useCaseMock.Verify(x => x.Handle(
            It.Is<AuthenticateCustomerInput>(input => input.CorrelationId == correlationId && input.Cpf == CPF),
            It.IsAny<CancellationToken>()
        ), Times.Once);
    }

    [Fact(DisplayName = "Run >> Should return 401 without body >> When use case fails")]
    public async Task Run_ShouldReturn401WithoutBody_WhenUseCaseFails()
    {
        // Arrange
        Output output = new();
        output.AddErrorMessage("Unable to authenticate customer");
        SetupUseCase(output);

        // Act
        var result = await _function.Run(CreateRequest(CreateBody(Guid.NewGuid(), CPF)), CancellationToken.None);

        // Assert
        result.Should().BeOfType<UnauthorizedResult>();
    }

    [Fact(DisplayName = "Run >> Should return 400 with the validation errors >> When request is invalid")]
    public async Task Run_ShouldReturn400WithTheValidationErrors_WhenRequestIsInvalid()
    {
        // Act
        var result = await _function.Run(CreateRequest(CreateBody(Guid.Empty, "52998224724")), CancellationToken.None);

        // Assert
        var output = result.Should().BeOfType<BadRequestObjectResult>().Which.Value.Should().BeOfType<Output>().Subject;
        output.IsValid.Should().BeFalse();
        output.ErrorMessages.Should().HaveCount(2).And.Contain("Invalid CPF.");
        _useCaseMock.Verify(x => x.Handle(It.IsAny<AuthenticateCustomerInput>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory(DisplayName = "Run >> Should return 400 >> When body is not a valid request")]
    [InlineData("{ invalid json")]
    [InlineData("null")]
    [InlineData("")]
    public async Task Run_ShouldReturn400_WhenBodyIsNotAValidRequest(string body)
    {
        // Act
        var result = await _function.Run(CreateRequest(body), CancellationToken.None);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>()
            .Which.Value.Should().BeOfType<Output>()
            .Which.ErrorMessages.Should().ContainSingle().Which.Should().Be("Invalid request body.");
        _useCaseMock.Verify(x => x.Handle(It.IsAny<AuthenticateCustomerInput>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "Run >> Should return 415 >> When content type is not JSON")]
    public async Task Run_ShouldReturn415_WhenContentTypeIsNotJson()
    {
        // Act
        var result = await _function.Run(CreateRequest(CreateBody(Guid.NewGuid(), CPF), "text/plain"), CancellationToken.None);

        // Assert
        result.Should().BeOfType<UnsupportedMediaTypeResult>();
        _useCaseMock.Verify(x => x.Handle(It.IsAny<AuthenticateCustomerInput>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
