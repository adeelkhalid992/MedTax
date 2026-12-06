namespace MedTax.Application.Abstractions.Persistence;

public sealed record TenantRecord(
    Guid Id,
    string Name,
    string NtnOrCnic,
    string Province,
    string Address,
    string? FbrBearerTokenSandbox,
    string? FbrBearerTokenProduction,
    DateOnly? FbrSandboxTokenExpiresAt,
    DateOnly? FbrProductionTokenExpiresAt,
    bool UseSandbox);

public interface ITenantRepository
{
    Task<TenantRecord?> GetAsync(Guid tenantId, CancellationToken ct);

    Task<Guid?> ResolveIdBySlugAsync(string slug, CancellationToken ct);

    Task UpsertFbrSandboxTokenAsync(Guid tenantId, string bearerToken, DateOnly? expiresAt, CancellationToken ct);

    Task UpsertFbrProductionTokenAsync(Guid tenantId, string bearerToken, DateOnly? expiresAt, CancellationToken ct);

    Task UpdateUseSandboxAsync(Guid tenantId, bool useSandbox, CancellationToken ct);
}