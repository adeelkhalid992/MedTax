using MedTax.Application.Reports;
using MedTax.Domain.Entities;

namespace MedTax.UnitTests;

public sealed class MonthlyRevenueBuilderTests
{
    [Fact]
    public void Build_fills_six_months_with_zeros_and_totals()
    {
        var asOf = new DateOnly(2026, 6, 15);
        var billings = new[]
        {
            new BillingInvoice
            {
                InvoiceDate = new DateOnly(2026, 6, 1),
                GrandTotal = 1000m,
            },
            new BillingInvoice
            {
                InvoiceDate = new DateOnly(2026, 4, 20),
                GrandTotal = 500m,
            },
        };

        var rows = MonthlyRevenueBuilder.Build(billings, 6, asOf);

        Assert.Equal(6, rows.Count);
        Assert.Equal("2026-01", rows[0].Month);
        Assert.Equal("2026-06", rows[^1].Month);
        Assert.Equal(1000m, rows.Single(r => r.Month == "2026-06").GrandTotal);
        Assert.Equal(500m, rows.Single(r => r.Month == "2026-04").GrandTotal);
        Assert.Equal(0m, rows.Single(r => r.Month == "2026-05").GrandTotal);
    }
}