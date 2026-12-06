using Microsoft.Data.SqlClient;

namespace MedTax.Infrastructure.Persistence;

public interface ISqlConnectionFactory
{
    Task<SqlConnection> OpenAsync(Guid tenantId, CancellationToken ct, bool bypassRls = false);
}

public sealed class SqlConnectionFactory(string connectionString) : ISqlConnectionFactory
{
    public async Task<SqlConnection> OpenAsync(Guid tenantId, CancellationToken ct, bool bypassRls = false)
    {
        var conn = new SqlConnection(connectionString);
        await conn.OpenAsync(ct);
        await using var cmd = conn.CreateCommand();
        if (bypassRls)
        {
            cmd.CommandText = "EXEC sp_set_session_context @key=N'BypassRls', @value=1;";
        }
        else
        {
            cmd.CommandText = "EXEC sp_set_session_context @key=N'TenantId', @value=@tid;";
            cmd.Parameters.AddWithValue("@tid", tenantId);
        }
        await cmd.ExecuteNonQueryAsync(ct);
        return conn;
    }
}