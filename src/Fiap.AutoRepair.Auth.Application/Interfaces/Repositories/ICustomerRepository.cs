using Fiap.AutoRepair.Auth.Domain.Entities;

namespace Fiap.AutoRepair.Auth.Application.Interfaces.Repositories;

public interface ICustomerRepository
{
    Task<Customer?> GetByDocumentAsync(string document, CancellationToken cancellationToken);
}
