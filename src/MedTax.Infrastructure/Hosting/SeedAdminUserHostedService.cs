using Dapper;
using MedTax.Application.Abstractions.Persistence;
using MedTax.Application.Abstractions.Security;
using MedTax.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MedTax.Infrastructure.Hosting;

/// <summary>
/// Seeds an initial tenant admin user for hosted environments (Staging/Production) when explicitly configured.
/// Safe-by-default: does nothing unless <c>SeedAdmin:Password</c> (or env <c>SEED_ADMIN_PASSWORD</c>) is provided.
/// </summary>
public sealed class SeedAdminUserHostedService(
    ISqlConnectionFactory db,
    IServiceProvider services,
    IPasswordHasher passwordHasher,
    IConfiguration configuration,
    ILogger<SeedAdminUserHostedService> logger) : IHostedService
{
    private static readonly Guid DefaultAdminUserId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        // Only run when explicitly configured.
        var password = configuration["SeedAdmin:Password"] ?? configuration["SEED_ADMIN_PASSWORD"];
        if (string.IsNullOrWhiteSpace(password))
            return;

        var username = (configuration["SeedAdmin:Username"] ?? "admin").Trim().ToLowerInvariant();
        var role = (configuration["SeedAdmin:Role"] ?? "Admin").Trim();
        var rotate = configuration.GetValue("SeedAdmin:RotatePassword", false);

        var tenantSlug = (configuration["SeedAdmin:TenantSlug"] ?? "demo-medical").Trim().ToLowerInvariant();
        Guid? tenantId;
        await using var scope = services.CreateAsyncScope();
        var tenants = scope.ServiceProvider.GetRequiredService<ITenantRepository>();
        try
        {
            tenantId = await tenants.ResolveIdBySlugAsync(tenantSlug, cancellationToken);
        }
        catch (SqlException ex) when (ex.Number == 208 /* Invalid object name */)
        {
            // Schema not ready (migrations not applied yet). Never crash the API on startup.
            logger.LogWarning(ex, "Seed admin skipped: database schema not ready (run MedTax migrations).");
            return;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Seed admin skipped due to unexpected error.");
            return;
        }

        if (tenantId is null)
        {
            logger.LogWarning("Seed admin skipped: tenant slug '{TenantSlug}' not found.", tenantSlug);
            return;
        }

        // Resolve outlet id: explicit override > first active outlet.
        var outletIdConfig = configuration["SeedAdmin:DefaultOutletId"];
        Guid outletId;
        if (!string.IsNullOrWhiteSpace(outletIdConfig) && Guid.TryParse(outletIdConfig, out var parsedOutletId))
        {
            outletId = parsedOutletId;
        }
        else
        {
            try
            {
                await using var conn = await db.OpenAsync(tenantId.Value, cancellationToken, bypassRls: true);
                var resolvedOutletId = await conn.QuerySingleOrDefaultAsync<Guid?>(
                    """
                    SELECT TOP (1) Id
                    FROM org.Outlets
                    WHERE TenantId = @tenantId AND IsActive = 1
                    ORDER BY Name
                    """,
                    new { tenantId });
                if (resolvedOutletId is null)
                {
                    logger.LogWarning("Seed admin skipped: tenant '{TenantId}' has no active outlets.", tenantId);
                    return;
                }
                outletId = resolvedOutletId.Value;
            }
            catch (SqlException ex) when (ex.Number == 208 /* Invalid object name */)
            {
                logger.LogWarning(ex, "Seed admin skipped: database schema not ready (run MedTax migrations).");
                return;
            }
        }

        try
        {
            await SeedOrRotateAsync(tenantId.Value, username, password, role, outletId, rotate, cancellationToken);
        }
        catch (SqlException ex) when (ex.Number == 208 /* Invalid object name */)
        {
            logger.LogWarning(ex, "Seed admin skipped: database schema not ready (run MedTax migrations).");
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Seed admin skipped due to unexpected error.");
        }
    }

    private async Task SeedOrRotateAsync(
        Guid tenantId,
        string username,
        string password,
        string role,
        Guid outletId,
        bool rotatePassword,
        CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct, bypassRls: true);
        var existing = await conn.QuerySingleOrDefaultAsync<(Guid Id, string PasswordHash)?>(
            """
            SELECT TOP (1) Id, PasswordHash
            FROM tenant.Users
            WHERE TenantId = @tenantId AND Username = @username
            """,
            new { tenantId, username });

        var newHash = passwordHasher.Hash(password);

        if (existing is null)
        {
            var id = DefaultAdminUserId;
            await conn.ExecuteAsync(
                """
                INSERT INTO tenant.Users (Id, TenantId, Username, PasswordHash, Role, DefaultOutletId, IsActive)
                VALUES (@id, @tenantId, @username, @hash, @role, @outletId, 1)
                """,
                new { id, tenantId, username, hash = newHash, role, outletId });
            logger.LogInformation("Seeded tenant admin user '{Username}' for tenant '{TenantId}'.", username, tenantId);
            return;
        }

        if (!rotatePassword)
            return;

        await conn.ExecuteAsync(
            """
            UPDATE tenant.Users
            SET PasswordHash = @hash, DefaultOutletId = @outletId, Role = @role, IsActive = 1
            WHERE TenantId = @tenantId AND Username = @username
            """,
            new { tenantId, username, hash = newHash, outletId, role });
        logger.LogInformation("Rotated password for tenant admin user '{Username}' for tenant '{TenantId}'.", username, tenantId);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

