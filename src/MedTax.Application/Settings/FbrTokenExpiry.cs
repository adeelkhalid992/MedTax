using MedTax.Application.Abstractions.Persistence;

namespace MedTax.Application.Settings;

public static class FbrTokenExpiry
{
    public const int AlertWithinDays = 90;

    public static string? AlertCode(bool tokenReady, DateOnly? expiresAt, DateOnly asOf)
    {
        if (!tokenReady)
            return null;
        if (expiresAt is null)
            return "missing_expiry";
        if (expiresAt < asOf)
            return "expired";
        if (expiresAt <= asOf.AddDays(AlertWithinDays))
            return "expiring_soon";
        return null;
    }

    public static bool ActiveTokenReady(TenantRecord tenant) =>
        tenant.UseSandbox
            ? !string.IsNullOrWhiteSpace(tenant.FbrBearerTokenSandbox)
            : !string.IsNullOrWhiteSpace(tenant.FbrBearerTokenProduction);

    public static DateOnly? ActiveExpiresAt(TenantRecord tenant) =>
        tenant.UseSandbox ? tenant.FbrSandboxTokenExpiresAt : tenant.FbrProductionTokenExpiresAt;
}