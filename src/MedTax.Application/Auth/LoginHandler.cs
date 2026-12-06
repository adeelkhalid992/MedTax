using MedTax.Application.Abstractions.Persistence;
using MedTax.Application.Abstractions.Security;

namespace MedTax.Application.Auth;

public sealed record LoginCommand(string Username, string Password, string TenantSlug);

public sealed record LoginResult(
    string AccessToken,
    DateTime ExpiresAtUtc,
    Guid TenantId,
    Guid OutletId,
    string Role);

public sealed class LoginHandler(
    ITenantRepository tenants,
    IUserRepository users,
    IPasswordVerifier passwords,
    ILoginTokenFactory tokens)
{
    public async Task<LoginResult?> HandleAsync(LoginCommand command, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(command.Username) || string.IsNullOrWhiteSpace(command.Password))
            return null;

        var slug = string.IsNullOrWhiteSpace(command.TenantSlug) ? "demo-medical" : command.TenantSlug.Trim();
        var tenantId = await tenants.ResolveIdBySlugAsync(slug, ct);
        if (tenantId is null)
            return null;

        var user = await users.FindAsync(tenantId.Value, command.Username.Trim(), ct);
        if (user is null || !passwords.Verify(command.Password, user.PasswordHash))
            return null;

        var token = tokens.Create(user.TenantId, user.DefaultOutletId, user.Role, user.Id);
        return new LoginResult(token.AccessToken, token.ExpiresAtUtc, user.TenantId, user.DefaultOutletId, user.Role);
    }
}