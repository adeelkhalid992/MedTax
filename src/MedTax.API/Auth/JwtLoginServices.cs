using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using MedTax.Application.Abstractions.Security;
using MedTax.Infrastructure.Security;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace MedTax.API.Auth;

public sealed class Pbkdf2PasswordVerifier : IPasswordVerifier
{
    public bool Verify(string password, string storedHash) => PasswordHasher.Verify(password, storedHash);
}

public sealed class Pbkdf2PasswordHasher : IPasswordHasher
{
    public string Hash(string password) => PasswordHasher.Hash(password);
}

public sealed class JwtLoginTokenFactory(IOptions<JwtOptions> jwtOptions) : ILoginTokenFactory
{
    public LoginToken Create(Guid tenantId, Guid outletId, string role, Guid userId)
    {
        var opts = jwtOptions.Value;
        var expires = DateTime.UtcNow.AddMinutes(opts.ExpiryMinutes);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new("tenant_id", tenantId.ToString()),
            new("outlet_id", outletId.ToString()),
            new(ClaimTypes.Role, role),
        };
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(opts.SigningKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(opts.Issuer, opts.Audience, claims, expires: expires, signingCredentials: creds);
        var access = new JwtSecurityTokenHandler().WriteToken(token);
        return new LoginToken(access, expires);
    }
}