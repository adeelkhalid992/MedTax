namespace MedTax.Domain.Auth;

public static class TenantRoles
{
    public const string Admin = "Admin";
    public const string BillingClerk = "BillingClerk";

    /// <summary>Comma-separated list for <see cref="Microsoft.AspNetCore.Authorization.AuthorizeAttribute.Roles"/>.</summary>
    public const string AdminAndBillingClerk = $"{Admin},{BillingClerk}";
}