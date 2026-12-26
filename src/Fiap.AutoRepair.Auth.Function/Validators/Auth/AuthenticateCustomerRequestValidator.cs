using Fiap.AutoRepair.Auth.Application.Commons;
using Fiap.AutoRepair.Auth.Function.Requests.Auth;
using FluentValidation;

namespace Fiap.AutoRepair.Auth.Function.Validators.Auth;

public sealed class AuthenticateCustomerRequestValidator : AbstractValidator<AuthenticateCustomerRequest>
{
    private const int CPF_SIZE = 11;

    public AuthenticateCustomerRequestValidator()
    {
        RuleFor(request => request.CorrelationId)
            .NotEmpty();

        RuleFor(request => request.Cpf)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(cpf => cpf.Length == CPF_SIZE)
            .WithMessage("Should be 11")
            .Must(cpf => cpf.IsValidCpf())
            .WithMessage("Invalid CPF.");
    }
}
