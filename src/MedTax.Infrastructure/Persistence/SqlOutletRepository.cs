using Dapper;
using MedTax.Application.Abstractions.Persistence;

namespace MedTax.Infrastructure.Persistence;

public sealed class SqlOutletRepository(ISqlConnectionFactory db) : IOutletRepository
{
    public Task<TenantOutlet?> GetAsync(Guid tenantId, Guid outletId, CancellationToken ct) =>
        GetInternalAsync(tenantId, outletId, activeOnly: true, ct);

    public Task<TenantOutlet?> GetByIdAsync(Guid tenantId, Guid outletId, CancellationToken ct) =>
        GetInternalAsync(tenantId, outletId, activeOnly: false, ct);

    public async Task<TenantOutlet?> FindByNameAsync(Guid tenantId, string name, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct);
        return await conn.QuerySingleOrDefaultAsync<TenantOutlet>(
            """
            SELECT Id, Name, IsActive
            FROM org.Outlets
            WHERE TenantId = @tenantId AND Name = @name
            """,
            new { tenantId, name });
    }

    public Task<IReadOnlyList<TenantOutlet>> ListActiveAsync(Guid tenantId, CancellationToken ct) =>
        ListAsync(tenantId, includeInactive: false, ct);

    public async Task<IReadOnlyList<TenantOutlet>> ListAsync(Guid tenantId, bool includeInactive, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct);
        var sql = includeInactive
            ? """
              SELECT Id, Name, IsActive
              FROM org.Outlets
              WHERE TenantId = @tenantId
              ORDER BY Name
              """
            : """
              SELECT Id, Name, IsActive
              FROM org.Outlets
              WHERE TenantId = @tenantId AND IsActive = 1
              ORDER BY Name
              """;
        var rows = await conn.QueryAsync<TenantOutlet>(sql, new { tenantId });
        return rows.ToList();
    }

    public async Task CreateAsync(Guid tenantId, TenantOutlet outlet, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct);
        await conn.ExecuteAsync(
            """
            INSERT INTO org.Outlets (Id, TenantId, Name, OutletType, FiscalMode, IsActive)
            VALUES (@Id, @tenantId, @Name, 1, 2, @IsActive)
            """,
            new { outlet.Id, tenantId, outlet.Name, outlet.IsActive });
    }

    public async Task UpdateAsync(Guid tenantId, TenantOutlet outlet, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct);
        var rows = await conn.ExecuteAsync(
            """
            UPDATE org.Outlets SET Name = @Name, IsActive = @IsActive
            WHERE TenantId = @tenantId AND Id = @Id
            """,
            new { tenantId, outlet.Id, outlet.Name, outlet.IsActive });
        if (rows == 0)
            throw new InvalidOperationException("outlet_not_found");
    }

    private async Task<TenantOutlet?> GetInternalAsync(Guid tenantId, Guid outletId, bool activeOnly, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct);
        var sql = activeOnly
            ? """
              SELECT Id, Name, IsActive FROM org.Outlets
              WHERE TenantId = @tenantId AND Id = @outletId AND IsActive = 1
              """
            : """
              SELECT Id, Name, IsActive FROM org.Outlets
              WHERE TenantId = @tenantId AND Id = @outletId
              """;
        return await conn.QuerySingleOrDefaultAsync<TenantOutlet>(sql, new { tenantId, outletId });
    }
}