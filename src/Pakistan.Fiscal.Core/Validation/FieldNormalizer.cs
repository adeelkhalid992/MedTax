using System.Text.RegularExpressions;

namespace Pakistan.Fiscal.Core.Validation;

public static partial class FieldNormalizer
{
    [GeneratedRegex(@"^\d{13}$")]
    private static partial Regex CnicRegex();

    [GeneratedRegex(@"^(?:\d{7,8}|[A-Z]\d{6,7})$")]
    private static partial Regex NtnRegex();

    public static string DigitsOnly(string? value) =>
        string.IsNullOrWhiteSpace(value) ? string.Empty : new string(value.Where(char.IsDigit).ToArray());

    public static bool IsNtnWithCheckDigit(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        var normalized = value.Trim().ToUpperInvariant().Replace("-", "");
        return NtnRegex().IsMatch(normalized);
    }

    public static string ToFbrNtnCore(string? ntn)
    {
        if (string.IsNullOrWhiteSpace(ntn)) return string.Empty;
        var normalized = ntn.Trim().ToUpperInvariant().Replace("-", "");
        if (normalized.Length >= FieldLimits.NtnFbrCoreDigits && char.IsLetter(normalized[0]))
            return normalized[..FieldLimits.NtnFbrCoreDigits];
        var digits = DigitsOnly(normalized);
        return digits.Length >= FieldLimits.NtnFbrCoreDigits
            ? digits[..FieldLimits.NtnFbrCoreDigits]
            : digits;
    }

    public static string ToFbrRegistrationNumber(string? ntn, string? cnic = null)
    {
        if (IsNtnWithCheckDigit(ntn))
            return ToFbrNtnCore(ntn);

        var cnicDigits = DigitsOnly(cnic);
        if (cnicDigits.Length == FieldLimits.CnicDigits)
            return cnicDigits;

        return ToFbrNtnCore(ntn);
    }

    public static bool IsValidCnic(string? value)
    {
        var digits = DigitsOnly(value);
        return digits.Length == FieldLimits.CnicDigits && CnicRegex().IsMatch(digits);
    }

    public static decimal RoundInvoiceMoney(decimal value) =>
        Math.Round(value, FieldLimits.FeeDecimalPlaces, MidpointRounding.AwayFromZero);
}