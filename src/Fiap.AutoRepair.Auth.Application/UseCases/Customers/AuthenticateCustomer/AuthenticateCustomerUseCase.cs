using Fiap.AutoRepair.Auth.Application.Commons;
using Fiap.AutoRepair.Auth.Application.DTOs.Customers;
using Fiap.AutoRepair.Auth.Application.Interfaces.Repositories;
using Fiap.AutoRepair.Auth.Application.Interfaces.Services;
using Fiap.AutoRepair.Auth.Application.Interfaces.UseCases;
using Fiap.AutoRepair.Auth.Application.UseCases.Customers.AuthenticateCustomer.Boundaries;
using Microsoft.Extensions.Logging;

namespace Fiap.AutoRepair.Auth.Application.UseCases.Customers.AuthenticateCustomer;

public class AuthenticateCustomerUseCase(
    ICustomerRepository customerRepository,
    IJwtService jwtService,
    IAuthMetrics metrics,
    ILogger<AuthenticateCustomerUseCase> logger
) : IAuthenticateCustomerUseCase
{
    private readonly ICustomerRepository _customerRepository = customerRepository;
    private readonly IJwtService _jwtService = jwtService;
    private readonly IAuthMetrics _metrics = metrics;
    private readonly ILogger<AuthenticateCustomerUseCase> _logger = logger;

    public async Task<Output> Handle(AuthenticateCustomerInput input, CancellationToken cancellationToken)
    {
        Output output = new();

        var customer = await _customerRepository.GetByDocumentAsync(input.Cpf, cancellationToken);

        if (customer is null)
        {
            _logger.LogWarning(
                "[{CorrelationId}] | Customer not found with CPF [{Cpf}].",
                input.CorrelationId,
                input.Cpf.MaskCpf()
            );

            _metrics.CustomerAuthenticationFailed(AuthFailureReasons.CustomerNotFound);
            output.AddErrorMessage("Unable to authenticate customer");
            return output;
        }

        if (!customer.IsActive)
        {
            _logger.LogWarning(
                "[{CorrelationId}] | Customer [{CustomerId}] is inactive.",
                input.CorrelationId,
                customer.Id
            );

            _metrics.CustomerAuthenticationFailed(AuthFailureReasons.CustomerInactive);
            output.AddErrorMessage("Unable to authenticate customer");
            return output;
        }

        var accessToken = _jwtService.GenerateToken(customer);
        _metrics.CustomerAuthenticated();

        _logger.LogInformation(
            "[{CorrelationId}] | Customer [{CustomerId}] authenticated.",
            input.CorrelationId,
            customer.Id
        );

        output.AddResult(new AuthenticateCustomerResponse(accessToken));
        return output;
    }
}
