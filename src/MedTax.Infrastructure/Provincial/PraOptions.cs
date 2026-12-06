namespace MedTax.Infrastructure.Provincial;

public sealed class PraOptions
{
    public const string Section = "Pra";

    /// <summary>PRA eIMS HTTP base URL (confirm with PRA after registration).</summary>
    public string BaseUrl { get; set; } = "";

    public bool UseMockClient { get; set; } = true;

    public int TimeoutSeconds { get; set; } = 30;
}