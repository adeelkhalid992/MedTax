using MedTax.Infrastructure.Security;

namespace MedTax.Infrastructure.Persistence;

/// <summary>Development/demo credentials. SQL seed and in-memory login use the same verifier.</summary>
internal static class DevCredentialHashes
{
    private static readonly Lazy<string> AdminPassword = new(() => PasswordHasher.Hash("admin"));

    internal static string Admin => AdminPassword.Value;
}