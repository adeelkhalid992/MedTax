using Microsoft.Data.SqlClient;

namespace MedTax.Infrastructure.Persistence;

/// <summary>
/// Detects whether a numbered migration was already applied before <c>dbo.__MedTaxMigrations</c> existed.
/// </summary>
internal static class MigrationBaselineProbe
{
    private static readonly Guid DemoTenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public static Task<bool> IsAlreadyAppliedAsync(SqlConnection conn, string scriptFileName, CancellationToken ct) =>
        scriptFileName switch
        {
            "001_core_schema.sql" => ScalarBitAsync(conn, "SELECT CASE WHEN OBJECT_ID(N'tenant.Tenants', N'U') IS NOT NULL THEN 1 ELSE 0 END", ct),
            "002_row_level_security.sql" => ScalarBitAsync(conn, "SELECT CASE WHEN EXISTS (SELECT 1 FROM sys.security_policies WHERE name = N'HospitalTenantIsolationPolicy') THEN 1 ELSE 0 END", ct),
            "003_seed_demo_tenant.sql" => ScalarBitAsync(conn, $"SELECT CASE WHEN EXISTS (SELECT 1 FROM tenant.Tenants WHERE Id = '{DemoTenantId}') THEN 1 ELSE 0 END", ct),
            "004_cnic_encryption.sql" => ScalarBitAsync(conn, "SELECT CASE WHEN COL_LENGTH(N'patient.Patients', N'CnicEncrypted') IS NOT NULL THEN 1 ELSE 0 END", ct),
            "005_provincial_submissions.sql" => TableExistsAsync(conn, "fiscal", "ProvincialSubmissions", ct),
            "006_catalog_services.sql" => TableExistsAsync(conn, "catalog", "Services", ct),
            "007_fbr_token_expiry.sql" => ScalarBitAsync(conn, "SELECT CASE WHEN COL_LENGTH(N'tenant.Tenants', N'FbrBearerTokenSandboxExpiresUtc') IS NOT NULL THEN 1 ELSE 0 END", ct),
            "008_tenant_users.sql" => TableExistsAsync(conn, "tenant", "Users", ct),
            "009_credit_notes.sql" => TableExistsAsync(conn, "billing", "CreditNotes", ct),
            "010_demo_emergency_outlet.sql" => ScalarBitAsync(conn, "SELECT CASE WHEN EXISTS (SELECT 1 FROM org.Outlets WHERE Id = N'22222222-2222-2222-2222-222222222333') THEN 1 ELSE 0 END", ct),
            "011_multiple_credit_notes.sql" => ScalarBitAsync(conn, "SELECT CASE WHEN COL_LENGTH(N'billing.CreditNoteLines', N'OriginalBillingLineId') IS NOT NULL THEN 1 ELSE 0 END", ct),
            "012_demo_tenant_medical_slug.sql" => ScalarBitAsync(conn, $"""
                SELECT CASE WHEN NOT EXISTS (
                    SELECT 1 FROM tenant.Tenants WHERE Id = '{DemoTenantId}' AND Slug = N'demo-hospital'
                ) THEN 1 ELSE 0 END
                """, ct),
            "013_pakistan_geo_reference.sql" => TableExistsAsync(conn, "ref", "Provinces", ct),
            "014_dashboard_sample_data.sql" => ScalarBitAsync(conn, """
                SELECT CASE WHEN EXISTS (
                    SELECT 1 FROM billing.Billings WHERE InvoiceNumber = N'INV-2044'
                ) THEN 1 ELSE 0 END
                """, ct),
            _ => Task.FromResult(false),
        };

    private static Task<bool> TableExistsAsync(SqlConnection conn, string schema, string table, CancellationToken ct) =>
        ScalarBitAsync(
            conn,
            $"SELECT CASE WHEN OBJECT_ID(N'{schema}.{table}', N'U') IS NOT NULL THEN 1 ELSE 0 END",
            ct);

    private static async Task<bool> ScalarBitAsync(SqlConnection conn, string sql, CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        var result = await cmd.ExecuteScalarAsync(ct);
        return result is 1 or true;
    }
}