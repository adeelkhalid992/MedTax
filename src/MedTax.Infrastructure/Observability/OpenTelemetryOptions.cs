namespace MedTax.Infrastructure.Observability;

public sealed class OpenTelemetryOptions
{
    public const string SectionName = "OpenTelemetry";

    public string? OtlpEndpoint { get; set; }
    public string Environment { get; set; } = "staging";
    public bool ExportLogs { get; set; }
}