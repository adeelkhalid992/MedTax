namespace MedTax.Application.Reports;

internal static class DashboardPeriod
{
    public const int DefaultDays = 30;

    public static (DateOnly From, DateOnly To) Resolve(DateOnly asOf, DateOnly? from, DateOnly? to)
    {
        var periodTo = to ?? asOf;
        var periodFrom = from ?? periodTo.AddDays(-DefaultDays);
        if (periodFrom > periodTo)
            throw new InvalidOperationException("report_date_range_invalid");

        return (periodFrom, periodTo);
    }
}