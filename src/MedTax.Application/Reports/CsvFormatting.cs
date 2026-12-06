namespace MedTax.Application.Reports;

internal static class CsvFormatting
{
    internal static string Escape(string value)
    {
        if (value.Contains('"'))
            value = value.Replace("\"", "\"\"", StringComparison.Ordinal);
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
            return $"\"{value}\"";
        return value;
    }
}