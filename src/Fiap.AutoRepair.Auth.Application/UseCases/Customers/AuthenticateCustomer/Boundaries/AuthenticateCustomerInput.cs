namespace Fiap.AutoRepair.Auth.Application.UseCases.Customers.AuthenticateCustomer.Boundaries;

public sealed record AuthenticateCustomerInput(
    Guid CorrelationId,
    string Cpf
);
