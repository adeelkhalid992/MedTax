namespace MedTax.API.Auth;

public sealed class JwtOptions
{
    public const string Section = "Jwt";
    public string Issuer { get; set; } = "MedTax";
    public string Audience { get; set; } = "MedTax.Web";
    public string SigningKey { get; set; } = "MedTax_Dev_Signing_Key_Change_In_Production_Min32Chars!";
    public int ExpiryMinutes { get; set; } = 480;
}