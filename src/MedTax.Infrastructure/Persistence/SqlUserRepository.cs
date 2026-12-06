using Dapper;
using MedTax.Application.Abstractions.Persistence;

namespace MedTax.Infrastructure.Persistence;

public sealed class SqlUserRepository(ISqlConnectionFactory db) : IUserRepository
{
    public async Task<TenantUser?> FindAsync(Guid tenantId, string username, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct, bypassRls: true);
        return await conn.QuerySingleOrDefaultAsync<TenantUser>(
            """
            SELECT Id, TenantId, DefaultOutletId, Username, PasswordHash, Role, IsActive
            FROM tenant.Users
            WHERE TenantId = @tenantId AND Username = @username AND IsActive = 1
            """,
            new { tenantId, username });
    }

    public async Task<TenantUser?> GetByIdAsync(Guid tenantId, Guid userId, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct, bypassRls: true);
        return await conn.QuerySingleOrDefaultAsync<TenantUser>(
            """
            SELECT Id, TenantId, DefaultOutletId, Username, PasswordHash, Role, IsActive
            FROM tenant.Users
            WHERE TenantId = @tenantId AND Id = @userId AND IsActive = 1
            """,
            new { tenantId, userId });
    }

    public async Task<TenantUserAccount?> GetAccountAsync(Guid tenantId, Guid userId, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct, bypassRls: true);
        return await conn.QuerySingleOrDefaultAsync<TenantUserAccount>(
            """
            SELECT Id, TenantId, DefaultOutletId, Username, Role, IsActive
            FROM tenant.Users
            WHERE TenantId = @tenantId AND Id = @userId
            """,
            new { tenantId, userId });
    }

    public async Task<TenantUser?> FindByUsernameAnyStateAsync(Guid tenantId, string username, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct, bypassRls: true);
        return await conn.QuerySingleOrDefaultAsync<TenantUser>(
            """
            SELECT Id, TenantId, DefaultOutletId, Username, PasswordHash, Role, IsActive
            FROM tenant.Users
            WHERE TenantId = @tenantId AND Username = @username
            """,
            new { tenantId, username });
    }

    public async Task<IReadOnlyList<TenantUserAccount>> ListAccountsAsync(
        Guid tenantId,
        bool includeInactive,
        CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct, bypassRls: true);
        var sql = includeInactive
            ? """
              SELECT Id, TenantId, DefaultOutletId, Username, Role, IsActive
              FROM tenant.Users WHERE TenantId = @tenantId
              """
            : """
              SELECT Id, TenantId, DefaultOutletId, Username, Role, IsActive
              FROM tenant.Users WHERE TenantId = @tenantId AND IsActive = 1
              """;
        var rows = await conn.QueryAsync<TenantUserAccount>(sql, new { tenantId });
        return rows.ToList();
    }

    public async Task CreateAsync(TenantUserAccount account, string passwordHash, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(account.TenantId, ct, bypassRls: true);
        await conn.ExecuteAsync(
            """
            INSERT INTO tenant.Users (Id, TenantId, Username, PasswordHash, Role, DefaultOutletId, IsActive)
            VALUES (@Id, @TenantId, @Username, @passwordHash, @Role, @DefaultOutletId, @IsActive)
            """,
            new
            {
                account.Id,
                account.TenantId,
                account.Username,
                passwordHash,
                account.Role,
                account.DefaultOutletId,
                account.IsActive,
            });
    }

    public async Task UpdateAsync(Guid tenantId, TenantUserAccount account, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct, bypassRls: true);
        var rows = await conn.ExecuteAsync(
            """
            UPDATE tenant.Users
            SET Role = @Role, DefaultOutletId = @DefaultOutletId, IsActive = @IsActive
            WHERE TenantId = @tenantId AND Id = @Id
            """,
            new
            {
                tenantId,
                account.Id,
                account.Role,
                account.DefaultOutletId,
                account.IsActive,
            });
        if (rows == 0)
            throw new InvalidOperationException("user_not_found");
    }

    public async Task UpdatePasswordHashAsync(Guid tenantId, Guid userId, string passwordHash, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct, bypassRls: true);
        var rows = await conn.ExecuteAsync(
            """
            UPDATE tenant.Users SET PasswordHash = @passwordHash
            WHERE TenantId = @tenantId AND Id = @userId AND IsActive = 1
            """,
            new { tenantId, userId, passwordHash });
        if (rows == 0)
            throw new InvalidOperationException("user_not_found");
    }
}