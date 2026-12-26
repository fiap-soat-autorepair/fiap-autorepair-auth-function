using System.Data;
using Fiap.AutoRepair.Auth.Application.Interfaces.Repositories;
using Fiap.AutoRepair.Auth.Domain.Entities;
using Microsoft.Data.SqlClient;

namespace Fiap.AutoRepair.Auth.Infrastructure.Repositories;

internal sealed class CustomerRepository(string connectionString) : ICustomerRepository
{
    private const int DOCUMENT_MAX_LENGTH = 14;

    private const string QUERY = "SELECT Id, Document, IsActive FROM dbo.Customers WHERE Document = @Document";

    // Nova tentativa em erro transitório: o Azure SQL free recusa conexões enquanto retoma do auto-pause (~1 min).
    // Mesmo limite do EnableRetryOnFailure da API: até 6 novas tentativas, com espera máxima de 30 s entre elas.
    private static readonly SqlRetryLogicBaseProvider RetryProvider =
        SqlConfigurableRetryFactory.CreateExponentialRetryProvider(new SqlRetryLogicOption
        {
            NumberOfTries = 7,
            DeltaTime = TimeSpan.FromSeconds(1),
            MaxTimeInterval = TimeSpan.FromSeconds(30)
        });

    public async Task<Customer?> GetByDocumentAsync(string document, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString) { RetryLogicProvider = RetryProvider };
        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(QUERY, connection);
        command.Parameters.Add(new SqlParameter("@Document", SqlDbType.NVarChar, DOCUMENT_MAX_LENGTH) { Value = document });

        await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SingleRow, cancellationToken);

        if (!await reader.ReadAsync(cancellationToken))
            return null;

        return new Customer(reader.GetGuid(0), reader.GetString(1), reader.GetBoolean(2));
    }
}
