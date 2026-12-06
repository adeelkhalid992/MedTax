using MedTax.Application.Abstractions.Persistence;
using MedTax.Application.Abstractions.Security;
using MedTax.SharedKernel.Abstractions;

namespace MedTax.Application.Auth;

public sealed record ChangePasswordCommand(string CurrentPassword, string NewPassword);

public sealed class ChangePasswordHandler(
    ITenantContext tenant,
    IUserRepository users,
    IPasswordVerifier passwords,
    IPasswordHasher hasher)
{
    public async Task HandleAsync(ChangePasswordCommand command, CancellationToken ct)
    {
        if (tenant.TenantId is not Guid tenantId || tenant.UserId is not Guid userId)
            throw new InvalidOperationException("auth_required");

        if (string.IsNullOrWhiteSpace(command.CurrentPassword) || string.IsNullOrWhiteSpace(command.NewPassword))
            throw new InvalidOperationException("password_required");

        if (command.NewPassword.Length < 8)
            throw new InvalidOperationException("password_too_short");

        var user = await users.GetByIdAsync(tenantId, userId, ct)
            ?? throw new InvalidOperationException("user_not_found");

        if (!passwords.Verify(command.CurrentPassword, user.PasswordHash))
            throw new InvalidOperationException("current_password_invalid");

        var hash = hasher.Hash(command.NewPassword);
        await users.UpdatePasswordHashAsync(tenantId, userId, hash, ct);
    }
}