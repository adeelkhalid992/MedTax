using System.Security.Cryptography;
using System.Text;
using MedTax.Application.Abstractions.Security;

namespace MedTax.Infrastructure.Persistence;

internal static class SecretBlob
{
    public static string? ReadToken(byte[]? data, ISecretProtector protector)
    {
        if (data is null || data.Length == 0)
            return null;

        if (data.Length >= 28)
        {
            try
            {
                return protector.Unprotect(data);
            }
            catch (InvalidOperationException) { }
            catch (CryptographicException) { }
        }

        return Encoding.UTF8.GetString(data);
    }

    public static byte[]? WriteToken(string? token, ISecretProtector protector) =>
        string.IsNullOrWhiteSpace(token) ? null : protector.Protect(token.Trim());
}