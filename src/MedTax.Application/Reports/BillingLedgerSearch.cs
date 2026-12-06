namespace MedTax.Application.Reports;

public static class BillingLedgerSearch
{
    public const int MinLength = 2;

    public static string? Normalize(string? search)
    {
        var trimmed = search?.Trim();
        return trimmed is { Length: >= MinLength } ? trimmed : null;
    }

    public static string ToSqlLikePattern(string normalized) =>
        $"%{EscapeLike(normalized)}%";

    private static string EscapeLike(string value) =>
        value.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]");
}