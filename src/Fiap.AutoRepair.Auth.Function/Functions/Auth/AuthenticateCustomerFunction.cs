using System.Text.Json;
using Fiap.AutoRepair.Auth.Application.Commons;
using Fiap.AutoRepair.Auth.Application.Interfaces.UseCases;
using Fiap.AutoRepair.Auth.Function.Mappers;
using Fiap.AutoRepair.Auth.Function.Requests.Auth;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;

namespace Fiap.AutoRepair.Auth.Function.Functions.Auth;

public sealed class AuthenticateCustomerFunction(
    IAuthenticateCustomerUseCase useCase,
    IValidator<AuthenticateCustomerRequest> validator
)
{
    private readonly IAuthenticateCustomerUseCase _useCase = useCase;
    private readonly IValidator<AuthenticateCustomerRequest> _validator = validator;

    [Function("AuthenticateCustomer")]
    public async Task<IActionResult> Run(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "auth/cpf")] HttpRequest httpRequest,
        CancellationToken cancellationToken
    )
    {
        if (!httpRequest.HasJsonContentType())
            return new UnsupportedMediaTypeResult();

        var request = await ReadRequestAsync(httpRequest, cancellationToken);

        if (request is null)
            return BadRequest(["Invalid request body."]);

        var validationResult = await _validator.ValidateAsync(request, cancellationToken);

        if (!validationResult.IsValid)
            return BadRequest(validationResult.Errors.Select(error => error.ErrorMessage));

        var result = await _useCase.Handle(request.MapToInput(), cancellationToken);

        if (!result.IsValid)
            return new UnauthorizedResult();

        return new OkObjectResult(result);
    }

    private static async Task<AuthenticateCustomerRequest?> ReadRequestAsync(
        HttpRequest httpRequest,
        CancellationToken cancellationToken
    )
    {
        try
        {
            return await httpRequest.ReadFromJsonAsync<AuthenticateCustomerRequest>(cancellationToken);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static BadRequestObjectResult BadRequest(IEnumerable<string> errorMessages)
    {
        Output output = new();
        output.AddErrorMessages(errorMessages);
        return new BadRequestObjectResult(output);
    }
}
