namespace MedTax.Application.Abstractions.Security;

public interface IPasswordVerifier
{
    bool Verify(string password, string storedHash);
}

public interface IPasswordHasher
{
    string Hash(string password);
}

public interface ILoginTokenFactory
{
    LoginToken Create(Guid tenantId, Guid outletId, string role, Guid userId);
}

public sealed record LoginToken(string AccessToken, DateTime ExpiresAtUtc);