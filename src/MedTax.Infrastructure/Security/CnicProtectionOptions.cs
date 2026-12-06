namespace MedTax.Infrastructure.Security;

public sealed class CnicProtectionOptions
{
    public const string Section = "Security:CnicEncryption";

    /// <summary>Base64-encoded 32-byte AES-256 key. Required when SQL persistence is enabled.</summary>
    public string KeyBase64 { get; set; } = "";
}