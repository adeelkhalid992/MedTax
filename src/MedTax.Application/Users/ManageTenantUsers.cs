using MedTax.Application.Abstractions.Persistence;
using MedTax.Application.Abstractions.Security;
using MedTax.Domain.Auth;
using MedTax.SharedKernel.Abstractions;
using Pakistan.Fiscal.Core.Validation;

namespace MedTax.Application.Users;

public sealed record TenantUserAccountDto(
    Guid Id,
    Guid DefaultOutletId,
    string Username,
    string Role,
    bool IsActive);

public sealed record CreateTenantUserCommand(string Username, string Password, string Role, Guid DefaultOutletId);

public sealed record UpdateTenantUserCommand(
    Guid UserId,
    string Role,
    Guid DefaultOutletId,
    bool IsActive,
    string? NewPassword);

public sealed class ListTenantUsersHandler(IUserRepository users, ITenantContext tenant)
{
    public async Task<IReadOnlyList<TenantUserAccountDto>> HandleAsync(bool includeInactive, CancellationToken ct)
    {
        if (tenant.TenantId is not Guid tenantId)
            throw new InvalidOperationException("tenant_required");

        var rows = await users.ListAccountsAsync(tenantId, includeInactive, ct);
        return rows
            .OrderBy(u => u.Username, StringComparer.OrdinalIgnoreCase)
            .Select(ToDto)
            .ToList();
    }

    internal static TenantUserAccountDto ToDto(TenantUserAccount u) =>
        new(u.Id, u.DefaultOutletId, u.Username, u.Role, u.IsActive);
}

public sealed class CreateTenantUserHandler(
    ITenantContext tenant,
    IUserRepository users,
    IPasswordHasher hasher)
{
    public async Task<TenantUserAccountDto> HandleAsync(CreateTenantUserCommand command, CancellationToken ct)
    {
        if (tenant.TenantId is not Guid tenantId)
            throw new InvalidOperationException("tenant_required");

        TenantUserRules.ValidateUsername(command.Username);
        TenantUserRules.ValidatePassword(command.Password);
        var role = TenantUserRules.NormalizeRole(command.Role);

        if (await users.FindByUsernameAnyStateAsync(tenantId, command.Username.Trim(), ct) is not null)
            throw new InvalidOperationException("user_duplicate_username");

        var id = Guid.NewGuid();
        var account = new TenantUserAccount(
            id,
            tenantId,
            command.DefaultOutletId,
            command.Username.Trim(),
            role,
            IsActive: true);

        await users.CreateAsync(account, hasher.Hash(command.Password), ct);
        return ListTenantUsersHandler.ToDto(account);
    }

}

internal static class TenantUserRules
{
    internal static void ValidateUsername(string username)
    {
        var u = username.Trim();
        if (u.Length < FieldLimits.TenantUsernameMin || u.Length > FieldLimits.TenantUsernameMax)
            throw new InvalidOperationException("username_invalid");
    }

    internal static void ValidatePassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
            throw new InvalidOperationException("password_too_short");
    }

    internal static string NormalizeRole(string role)
    {
        if (role.Equals(TenantRoles.Admin, StringComparison.OrdinalIgnoreCase))
            return TenantRoles.Admin;
        if (role.Equals(TenantRoles.BillingClerk, StringComparison.OrdinalIgnoreCase))
            return TenantRoles.BillingClerk;
        throw new InvalidOperationException("role_invalid");
    }
}

public sealed class UpdateTenantUserHandler(
    ITenantContext tenant,
    IUserRepository users,
    IPasswordHasher hasher)
{
    public async Task<TenantUserAccountDto> HandleAsync(UpdateTenantUserCommand command, CancellationToken ct)
    {
        if (tenant.TenantId is not Guid tenantId || tenant.UserId is not Guid actorId)
            throw new InvalidOperationException("auth_required");

        if (command.UserId == actorId && !command.IsActive)
            throw new InvalidOperationException("cannot_deactivate_self");

        var role = TenantUserRules.NormalizeRole(command.Role);
        if (command.NewPassword is not null)
            TenantUserRules.ValidatePassword(command.NewPassword);

        var existing = await users.GetAccountAsync(tenantId, command.UserId, ct)
            ?? throw new InvalidOperationException("user_not_found");

        var updated = existing with
        {
            Role = role,
            DefaultOutletId = command.DefaultOutletId,
            IsActive = command.IsActive,
        };

        await users.UpdateAsync(tenantId, updated, ct);
        if (command.NewPassword is not null)
            await users.UpdatePasswordHashAsync(tenantId, command.UserId, hasher.Hash(command.NewPassword), ct);

        return ListTenantUsersHandler.ToDto(updated);
    }
}