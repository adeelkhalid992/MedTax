namespace MedTax.Application.Abstractions.Persistence;

public sealed record TenantOutlet(Guid Id, string Name, bool IsActive);

public interface IOutletRepository
{
    Task<TenantOutlet?> GetAsync(Guid tenantId, Guid outletId, CancellationToken ct);

    Task<TenantOutlet?> GetByIdAsync(Guid tenantId, Guid outletId, CancellationToken ct);

    Task<TenantOutlet?> FindByNameAsync(Guid tenantId, string name, CancellationToken ct);

    Task<IReadOnlyList<TenantOutlet>> ListActiveAsync(Guid tenantId, CancellationToken ct);

    Task<IReadOnlyList<TenantOutlet>> ListAsync(Guid tenantId, bool includeInactive, CancellationToken ct);

    Task CreateAsync(Guid tenantId, TenantOutlet outlet, CancellationToken ct);

    Task UpdateAsync(Guid tenantId, TenantOutlet outlet, CancellationToken ct);
}