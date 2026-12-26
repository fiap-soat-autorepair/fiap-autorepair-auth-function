using Fiap.AutoRepair.Auth.Application.UseCases.Customers.AuthenticateCustomer.Boundaries;
using Fiap.AutoRepair.Auth.Function.Requests.Auth;

namespace Fiap.AutoRepair.Auth.Function.Mappers;

public static class AuthenticateCustomerMapper
{
    public static AuthenticateCustomerInput MapToInput(this AuthenticateCustomerRequest request)
    {
        return new(
            request.CorrelationId,
            request.Cpf
        );
    }
}
