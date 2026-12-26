using System.Text.RegularExpressions;
using Fiap.AutoRepair.Auth.Application.IoC;
using Fiap.AutoRepair.Auth.Infrastructure.IoC;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Fiap.AutoRepair.Auth.IntegrationTests.Fixtures;

public sealed partial class DatabaseFixture : IAsyncLifetime
{
    private const string TestDatabaseName = "AuthIntegrationTestsDb";

    private const string DefaultMasterConnectionString =
        "Server=localhost,14331;User Id=sa;Password=Integration@Test123;TrustServerCertificate=True;";

    private const string DefaultTestConnectionString =
        "Server=localhost,14331;Database=AuthIntegrationTestsDb;User Id=sa;Password=Integration@Test123;TrustServerCertificate=True;";

    public const string JwtSecretKey = "integration-test-secret-key-min-32-chars!!";
    public const string JwtIssuer = "test-issuer";
    public const string JwtAudience = "test-audience";

    public IServiceProvider Services { get; private set; } = null!;

    public string ConnectionString { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        var masterConnectionString = Environment.GetEnvironmentVariable("ConnectionStrings__MasterConnection")
            ?? DefaultMasterConnectionString;

        ConnectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? DefaultTestConnectionString;

        await ExecuteSchemaScriptAsync(masterConnectionString);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = ConnectionString,
                ["Jwt:SecretKey"] = JwtSecretKey,
                ["Jwt:Issuer"] = JwtIssuer,
                ["Jwt:Audience"] = JwtAudience,
                ["Jwt:ExpirationInMinutes"] = "15"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddApplication();
        services.AddInfrastructure(configuration);

        Services = services.BuildServiceProvider();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public async Task InsertCustomerAsync(Guid id, string document, bool isActive)
    {
        const string sql = """
            INSERT INTO Customers (Id, Name, Document, Email, Phone, IsActive, CreatedAt, UpdatedAt)
            VALUES (@Id, 'Integration Customer', @Document, @Email, @Phone, @IsActive, SYSUTCDATETIME(), SYSUTCDATETIME())
            """;

        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", id);
        command.Parameters.AddWithValue("@Document", document);
        command.Parameters.AddWithValue("@IsActive", isActive);
        command.Parameters.AddWithValue("@Email", $"{id:N}@example.com");
        command.Parameters.AddWithValue("@Phone", TestData.Phone());
        await command.ExecuteNonQueryAsync();
    }

    [GeneratedRegex(@"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex GoBatchSeparator();

    private static async Task ExecuteSchemaScriptAsync(string connectionString)
    {
        var sqlPath = Environment.GetEnvironmentVariable("API_SCHEMA_SCRIPT");

        if (string.IsNullOrWhiteSpace(sqlPath) || !File.Exists(sqlPath))
            throw new InvalidOperationException(
                "Set API_SCHEMA_SCRIPT to the path of the API's db/init.sql (the schema is owned by the API repository). " +
                $"Current value: '{sqlPath}'.");

        var sql = await File.ReadAllTextAsync(sqlPath);
        sql = sql.Replace("$(DatabaseName)", TestDatabaseName);
        var batches = GoBatchSeparator().Split(sql);

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        foreach (var batch in batches)
        {
            var trimmed = batch.Trim();
            if (string.IsNullOrWhiteSpace(trimmed)) continue;

            await using var command = new SqlCommand(trimmed, connection);
            await command.ExecuteNonQueryAsync();
        }
    }
}
