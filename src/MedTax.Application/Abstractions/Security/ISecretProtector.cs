namespace MedTax.Application.Abstractions.Security;

public interface ISecretProtector
{
    byte[]? Protect(string? plaintext);

    string? Unprotect(byte[]? ciphertext);
}