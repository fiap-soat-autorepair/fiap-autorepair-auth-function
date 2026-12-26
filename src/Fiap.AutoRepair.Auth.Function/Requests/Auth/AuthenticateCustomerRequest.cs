namespace Fiap.AutoRepair.Auth.Function.Requests.Auth;

public sealed record AuthenticateCustomerRequest(
    Guid CorrelationId,
    string Cpf
);
