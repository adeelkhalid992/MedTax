using System.Net.Http.Json;
using MedTax.Application.Abstractions.Persistence;
using MedTax.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;

namespace MedTax.IntegrationTests;

public sealed class SqlRlsIsolationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public SqlRlsIsolationTests(WebApplicationFactory<Program> factory) => _factory = factory;

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task Rls_hides_other_tenant_patients()
    {
        if (!await SqlServerFixture.CanConnectAsync())
            return;

        var tenantA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var tenantB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var patientId = Guid.NewGuid();

        await EnsureTenantAsync(tenantA, "RLS Tenant A");
        await EnsureTenantAsync(tenantB, "RLS Tenant B");

        await using (var conn = await OpenWithTenantAsync(tenantA))
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO patient.Patients (Id, TenantId, MrNumber, Name, Province, District, CreatedAtUtc)
                VALUES (@id, @tid, @mr, N'RLS Isolated', N'Punjab', N'Lahore', SYSUTCDATETIME())
                """;
            cmd.Parameters.AddWithValue("@id", patientId);
            cmd.Parameters.AddWithValue("@tid", tenantA);
            cmd.Parameters.AddWithValue("@mr", $"MR-RLS-{patientId.ToString()[..8]}");
            await cmd.ExecuteNonQueryAsync();
        }

        await using (var conn = await OpenWithTenantAsync(tenantB))
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(1) FROM patient.Patients WHERE Id = @id";
            cmd.Parameters.AddWithValue("@id", patientId);
            var count = (int)(await cmd.ExecuteScalarAsync() ?? 0);
            Assert.Equal(0, count);
        }

        await using (var conn = await OpenWithTenantAsync(tenantA))
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(1) FROM patient.Patients WHERE Id = @id";
            cmd.Parameters.AddWithValue("@id", patientId);
            var count = (int)(await cmd.ExecuteScalarAsync() ?? 0);
            Assert.Equal(1, count);
        }
    }

    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task Api_with_sql_persists_patient_under_tenant()
    {
        if (!await SqlServerFixture.CanConnectAsync())
            return;

        var connectionString = SqlServerFixture.ConnectionString!;
        using var factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:Default", connectionString);
        });

        var client = factory.CreateClient();
        await IntegrationAuth.AuthenticateAdminAsync(client);

        var res = await client.PostAsJsonAsync("/api/v1/patients", new
        {
            name = "SQL Integration",
            cnic = "3520212345680",
            province = "Punjab",
            district = "Lahore",
        });
        res.EnsureSuccessStatusCode();

        using var scope = factory.Services.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IPatientRepository>();
        var list = await repo.SearchAsync(InMemorySeed.DemoTenantId, "SQL Integration", CancellationToken.None);
        Assert.NotEmpty(list);
    }

    private static async Task EnsureTenantAsync(Guid tenantId, string name)
    {
        await using var conn = new SqlConnection(SqlServerFixture.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            IF NOT EXISTS (SELECT 1 FROM tenant.Tenants WHERE Id = @id)
            INSERT INTO tenant.Tenants (Id, Name, Slug, NtnOrCnic, Province, Address, UseSandbox)
            VALUES (@id, @name, @slug, N'1234567', N'Punjab', N'Lahore', 1)
            """;
        cmd.Parameters.AddWithValue("@id", tenantId);
        cmd.Parameters.AddWithValue("@name", name);
        cmd.Parameters.AddWithValue("@slug", tenantId.ToString("N")[..16]);
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task<SqlConnection> OpenWithTenantAsync(Guid tenantId)
    {
        var conn = new SqlConnection(SqlServerFixture.ConnectionString);
        await conn.OpenAsync();
        await using var set = conn.CreateCommand();
        set.CommandText = "EXEC sp_set_session_context @key=N'TenantId', @value=@tid;";
        set.Parameters.AddWithValue("@tid", tenantId);
        await set.ExecuteNonQueryAsync();
        return conn;
    }
}