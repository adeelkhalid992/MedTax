using MedTax.Domain.Entities;

namespace MedTax.Application.Abstractions.Persistence;

public interface ICatalogRepository
{
    Task<IReadOnlyList<CatalogService>> ListActiveAsync(Guid tenantId, CancellationToken ct);

    Task<IReadOnlyList<CatalogService>> ListAllAsync(Guid tenantId, CancellationToken ct);

    Task<CatalogService?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct);

    Task<CatalogService> CreateAsync(CatalogService service, CancellationToken ct);

    Task UpdateAsync(CatalogService service, CancellationToken ct);
}