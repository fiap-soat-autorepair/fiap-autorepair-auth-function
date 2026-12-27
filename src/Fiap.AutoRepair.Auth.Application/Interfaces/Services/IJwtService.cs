using Fiap.AutoRepair.Auth.Domain.Entities;

namespace Fiap.AutoRepair.Auth.Application.Interfaces.Services;

public interface IJwtService
{
    string GenerateToken(Customer customer);
}
