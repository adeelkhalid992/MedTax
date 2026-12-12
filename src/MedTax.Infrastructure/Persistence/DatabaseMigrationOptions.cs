namespace MedTax.Infrastructure.Persistence;

public sealed class DatabaseMigrationOptions
{
    public const string Section = "Database:Migrations";

    /// <summary>When false, startup does not apply SQL scripts (use only for emergency bypass).</summary>
    public bool ApplyOnStartup { get; init; } = true;

    /// <summary>When false, skips optional demo seeds such as 014_dashboard_sample_data.sql.</summary>
    public bool IncludeOptionalSeeds { get; init; } = true;

    public static IReadOnlyList<string> OptionalScriptNames { get; } =
        ["014_dashboard_sample_data.sql"];
}