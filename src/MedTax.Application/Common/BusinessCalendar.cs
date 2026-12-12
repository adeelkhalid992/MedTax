namespace MedTax.Application.Common;

/// <summary>
/// Business-timezone helpers for Pakistan-facing products.
/// Use instead of <c>DateOnly.FromDateTime(DateTime.UtcNow)</c> when you need "today" in the clinic's calendar.
/// </summary>
public static class BusinessCalendar
{
    private static readonly TimeZoneInfo PakistanZone =
        TimeZoneInfo.FindSystemTimeZoneById("Asia/Karachi");

    /// <summary>Returns today's date in Pakistan Standard Time (UTC+5).</summary>
    public static DateOnly TodayInPakistan() =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, PakistanZone));

    /// <summary>Returns the current instant as a Pakistan wall-clock DateTime (for display only — do not persist).</summary>
    public static DateTime NowInPakistan() =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, PakistanZone);
}