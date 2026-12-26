using Fiap.AutoRepair.Auth.Application.Commons;
using Fiap.AutoRepair.Auth.Application.UseCases.Customers.AuthenticateCustomer.Boundaries;

namespace Fiap.AutoRepair.Auth.Application.Interfaces.UseCases;

public interface IAuthenticateCustomerUseCase
{
    Task<Output> Handle(AuthenticateCustomerInput input, CancellationToken cancellationToken);
}
