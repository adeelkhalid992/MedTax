namespace MedTax.Application.Abstractions.Persistence;

public sealed record TenantUser(
    Guid Id,
    Guid TenantId,
    Guid DefaultOutletId,
    string Username,
    string PasswordHash,
    string Role,
    bool IsActive = true);

public sealed record TenantUserAccount(
    Guid Id,
    Guid TenantId,
    Guid DefaultOutletId,
    string Username,
    string Role,
    bool IsActive);

public interface IUserRepository
{
    Task<TenantUser?> FindAsync(Guid tenantId, string username, CancellationToken ct);

    Task<TenantUser?> GetByIdAsync(Guid tenantId, Guid userId, CancellationToken ct);

    Task<TenantUserAccount?> GetAccountAsync(Guid tenantId, Guid userId, CancellationToken ct);

    Task<TenantUser?> FindByUsernameAnyStateAsync(Guid tenantId, string username, CancellationToken ct);

    Task<IReadOnlyList<TenantUserAccount>> ListAccountsAsync(Guid tenantId, bool includeInactive, CancellationToken ct);

    Task CreateAsync(TenantUserAccount account, string passwordHash, CancellationToken ct);

    Task UpdateAsync(Guid tenantId, TenantUserAccount account, CancellationToken ct);

    Task UpdatePasswordHashAsync(Guid tenantId, Guid userId, string passwordHash, CancellationToken ct);
}