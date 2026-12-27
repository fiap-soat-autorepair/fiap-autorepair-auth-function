using CpfCnpjLibrary;

namespace Fiap.AutoRepair.Auth.Application.Commons;

public static class StringExtensions
{
    private const int CPF_SIZE = 11;

    public static bool IsValidCpf(this string cpf) =>
        cpf.Length == CPF_SIZE && cpf.All(char.IsAsciiDigit) && Cpf.Validar(cpf);
}
