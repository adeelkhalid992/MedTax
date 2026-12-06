namespace Pakistan.Fiscal.Core.Pral;

public sealed class PralOptions
{
    public string SandboxPostUrl { get; set; } = "https://gw.fbr.gov.pk/di_data/v1/di/postinvoicedata_sb";
    public string ProductionPostUrl { get; set; } = "https://gw.fbr.gov.pk/di_data/v1/di/postinvoicedata";
    public int TimeoutSeconds { get; set; } = 30;
}