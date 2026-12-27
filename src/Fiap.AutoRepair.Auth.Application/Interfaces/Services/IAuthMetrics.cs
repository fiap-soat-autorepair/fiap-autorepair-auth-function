namespace Fiap.AutoRepair.Auth.Application.Interfaces.Services;

public interface IAuthMetrics
{
    void CustomerAuthenticated();

    void CustomerAuthenticationFailed(string reason);
}
