namespace MedTax.Infrastructure.Persistence;

internal static class ReportDateFilter
{
    internal static bool InUtcDateRange(DateTime submittedAtUtc, DateOnly? from, DateOnly? to)
    {
        var day = DateOnly.FromDateTime(submittedAtUtc);
        if (from.HasValue && day < from.Value)
            return false;
        if (to.HasValue && day > to.Value)
            return false;
        return true;
    }
}