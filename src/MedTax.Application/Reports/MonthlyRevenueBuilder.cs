using MedTax.Domain.Entities;

namespace MedTax.Application.Reports;

public sealed record MonthlyRevenuePoint(string Month, int InvoiceCount, decimal GrandTotal);

public static class MonthlyRevenueBuilder
{
    public const int DefaultMonths = 6;

    public static IReadOnlyList<MonthlyRevenuePoint> Build(
        IReadOnlyList<BillingInvoice> billings,
        int monthCount,
        DateOnly asOf)
    {
        if (monthCount < 1)
            monthCount = DefaultMonths;

        var monthStart = new DateOnly(asOf.Year, asOf.Month, 1);
        var buckets = billings
            .Where(b => b.InvoiceDate is not null)
            .GroupBy(b => (b.InvoiceDate!.Value.Year, b.InvoiceDate!.Value.Month))
            .ToDictionary(
                g => g.Key,
                g => new MonthlyRevenuePoint(
                    FormatMonth(g.Key.Year, g.Key.Month),
                    g.Count(),
                    g.Sum(x => x.GrandTotal)));

        var result = new List<MonthlyRevenuePoint>(monthCount);
        for (var i = monthCount - 1; i >= 0; i--)
        {
            var m = monthStart.AddMonths(-i);
            var key = (m.Year, m.Month);
            result.Add(
                buckets.TryGetValue(key, out var point)
                    ? point
                    : new MonthlyRevenuePoint(FormatMonth(key.Year, key.Month), 0, 0m));
        }

        return result;
    }

    private static string FormatMonth(int year, int month) =>
        $"{year:0000}-{month:00}";
}