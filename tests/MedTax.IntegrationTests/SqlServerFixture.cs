using Microsoft.Data.SqlClient;

namespace MedTax.IntegrationTests;

public static class SqlServerFixture
{
    public static string? ConnectionString =>
        Environment.GetEnvironmentVariable("MedTax_TEST_SQL")
        ?? Environment.GetEnvironmentVariable("ConnectionStrings__Default")
        ?? DefaultLocalDocker;

    private const string DefaultLocalDocker =
        "Server=127.0.0.1,14334;Database=MedTax;User Id=sa;Password=YourStrong!Passw0rd;TrustServerCertificate=True;Encrypt=True";

    public static bool IsConfigured => !string.IsNullOrWhiteSpace(ConnectionString);

    public static async Task<bool> CanConnectAsync(CancellationToken ct = default)
    {
        if (!IsConfigured)
            return false;
        try
        {
            await using var conn = new SqlConnection(ConnectionString);
            await conn.OpenAsync(ct);
            return true;
        }
        catch
        {
            return false;
        }
    }

}