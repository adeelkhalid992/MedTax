using Dapper;
using MedTax.Infrastructure.Persistence;
using MedTax.Infrastructure.Security;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MedTax.Infrastructure.Hosting;

/// <summary>Seeds demo admin for local SQL (Development/Docker only). Rotate password before production.</summary>
public sealed class DevAdminUserSeeder(
    ISqlConnectionFactory db,
    IHostEnvironment environment,
    ILogger<DevAdminUserSeeder> logger) : IHostedService
{
    private static readonly Guid AdminUserId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!environment.IsDevelopment()
            && !string.Equals(environment.EnvironmentName, "Docker", StringComparison.OrdinalIgnoreCase))
            return;

        try
        {
            await SeedAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Dev admin user seed skipped (is SQL running and migration 008 applied?)");
        }
    }

    private async Task SeedAsync(CancellationToken cancellationToken)
    {
        await using var conn = await db.OpenAsync(InMemorySeed.DemoTenantId, cancellationToken, bypassRls: true);
        var exists = await conn.ExecuteScalarAsync<int>(
            """
            SELECT COUNT(*) FROM tenant.Users
            WHERE TenantId = @tenantId AND Username = 'admin'
            """,
            new { tenantId = InMemorySeed.DemoTenantId });
        if (exists > 0)
            return;

        await conn.ExecuteAsync(
            """
            INSERT INTO tenant.Users (Id, TenantId, Username, PasswordHash, Role, DefaultOutletId)
            VALUES (@id, @tenantId, 'admin', @hash, 'Admin', @outletId)
            """,
            new
            {
                id = AdminUserId,
                tenantId = InMemorySeed.DemoTenantId,
                hash = PasswordHasher.Hash("admin"),
                outletId = InMemorySeed.DemoOutletId,
            });
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}