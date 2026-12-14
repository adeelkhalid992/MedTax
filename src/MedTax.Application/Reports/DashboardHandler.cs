using MedTax.Application.Abstractions.Persistence;
using MedTax.Application.Common;
using MedTax.Application.Settings;
using MedTax.Domain.Entities;

namespace MedTax.Application.Reports;

public sealed record DashboardSummary(
    DateOnly AsOfDate,
    DateOnly PeriodFrom,
    DateOnly PeriodTo,
    int TodayInvoiceCount,
    decimal TodaySubtotal,
    decimal TodayTax,
    decimal TodayGrandTotal,
    int FiscalPendingCount,
    int FiscalFailedCount,
    int FiscalPostedLast30Days,
    int ProvincialSubmissionsToday,
    int ProvincialFailedLast30Days,
    int ProvincialPostedLast30Days,
    decimal ProvincialTaxToday,
    decimal ProvincialTaxLast30Days,
    int ProvincialTaxableInvoicesLast30Days,
    int OutboxPendingCount,
    DateOnly? FbrActiveTokenExpiresAt,
    string? FbrTokenAlert,
    IReadOnlyList<MonthlyRevenuePoint> MonthlyRevenue,
    IReadOnlyList<OutletRevenuePoint> OutletRevenueLast30Days);

public sealed record OutletRevenuePoint(string OutletName, int InvoiceCount, decimal GrandTotal);

public sealed class DashboardHandler(
    IBillingRepository billings,
    IFiscalSubmissionRepository fiscal,
    IProvincialSubmissionRepository provincial,
    IOutboxRepository outbox,
    ITenantRepository tenants,
    IOutletRepository outlets)
{
    public async Task<DashboardSummary> HandleAsync(
        Guid tenantId,
        DateOnly? from,
        DateOnly? to,
        Guid? outletId,
        CancellationToken ct)
    {
        var today = BusinessCalendar.TodayInPakistan();
        var (periodFrom, periodTo) = DashboardPeriod.Resolve(today, from, to);

        if (outletId is Guid oid && await outlets.GetAsync(tenantId, oid, ct) is null)
        {
            return await EmptySummary(
                today,
                periodFrom,
                periodTo,
                await outbox.CountPendingAsync(tenantId, ct),
                tenantId,
                ct);
        }

        var monthWindowStart = new DateOnly(today.Year, today.Month, 1)
            .AddMonths(-(MonthlyRevenueBuilder.DefaultMonths - 1));
        var todayBillings = await billings.ListLedgerAsync(tenantId, today, today, outletId, null, null, includeDrafts: false, ct);
        var periodBillings = await billings.ListLedgerAsync(tenantId, periodFrom, periodTo, outletId, null, null, includeDrafts: false, ct);
        var monthlyWindow = await billings.ListLedgerAsync(tenantId, monthWindowStart, today, outletId, null, null, includeDrafts: false, ct);
        var monthlyRevenue = MonthlyRevenueBuilder.Build(
            monthlyWindow,
            MonthlyRevenueBuilder.DefaultMonths,
            today);
        var fiscalLog = await fiscal.ListAsync(tenantId, periodFrom, periodTo, ct);
        var provincialLog = await provincial.ListAsync(tenantId, periodFrom, periodTo, ct);
        HashSet<Guid>? periodBillingIds = outletId is null
            ? null
            : periodBillings.Select(b => b.Id).ToHashSet();
        var todayBillingIds = outletId is null
            ? null
            : todayBillings.Select(b => b.Id).ToHashSet();
        fiscalLog = FilterByBillingIds(fiscalLog, periodBillingIds, r => r.BillingId);
        provincialLog = FilterByBillingIds(provincialLog, periodBillingIds, r => r.BillingId);
        var outboxPending = await outbox.CountPendingAsync(tenantId, ct);
        var tenant = await tenants.GetAsync(tenantId, ct);
        var fbrExpires = tenant is null ? null : FbrTokenExpiry.ActiveExpiresAt(tenant);
        var fbrAlert = tenant is null
            ? null
            : FbrTokenExpiry.AlertCode(FbrTokenExpiry.ActiveTokenReady(tenant), fbrExpires, today);

        var outletList = await outlets.ListAsync(tenantId, includeInactive: true, ct);
        var outletNames = outletList.ToDictionary(o => o.Id, o => o.Name);
        var outletRevenue = periodBillings
            .GroupBy(b => b.OutletId)
            .Select(g => new OutletRevenuePoint(
                outletNames.GetValueOrDefault(g.Key) ?? "—",
                g.Count(),
                g.Sum(b => b.GrandTotal)))
            .OrderByDescending(x => x.GrandTotal)
            .ToList();

        var provincialToday = provincialLog.Where(r => DateOnly.FromDateTime(r.SubmittedAtUtc) == today);
        if (todayBillingIds is not null)
            provincialToday = provincialToday.Where(r => todayBillingIds.Contains(r.BillingId));

        return new DashboardSummary(
            today,
            periodFrom,
            periodTo,
            todayBillings.Count,
            todayBillings.Sum(b => b.Subtotal),
            todayBillings.Sum(b => b.TaxAmount),
            todayBillings.Sum(b => b.GrandTotal),
            periodBillings.Count(b => b.FiscalStatus == FiscalStatus.Pending),
            periodBillings.Count(b => b.FiscalStatus == FiscalStatus.Failed),
            fiscalLog.Count(r => r.Success),
            provincialToday.Count(),
            provincialLog.Count(r => !r.Success),
            provincialLog.Count(r => r.Success),
            todayBillings.Where(b => b.TaxAmount > 0).Sum(b => b.TaxAmount),
            periodBillings.Where(b => b.TaxAmount > 0).Sum(b => b.TaxAmount),
            periodBillings.Count(b => b.TaxAmount > 0),
            outboxPending,
            fbrExpires,
            fbrAlert,
            monthlyRevenue,
            outletRevenue);
    }

    private async Task<DashboardSummary> EmptySummary(
        DateOnly today,
        DateOnly periodFrom,
        DateOnly periodTo,
        int outboxPending,
        Guid tenantId,
        CancellationToken ct)
    {
        var tenant = await tenants.GetAsync(tenantId, ct);
        var fbrExpires = tenant is null ? null : FbrTokenExpiry.ActiveExpiresAt(tenant);
        var fbrAlert = tenant is null
            ? null
            : FbrTokenExpiry.AlertCode(FbrTokenExpiry.ActiveTokenReady(tenant), fbrExpires, today);
        var monthlyRevenue = MonthlyRevenueBuilder.Build([], MonthlyRevenueBuilder.DefaultMonths, today);
        return new DashboardSummary(
            today,
            periodFrom,
            periodTo,
            0,
            0m,
            0m,
            0m,
            0,
            0,
            0,
            0,
            0,
            0,
            0m,
            0m,
            0,
            outboxPending,
            fbrExpires,
            fbrAlert,
            monthlyRevenue,
            []);
    }

    private static List<T> FilterByBillingIds<T>(
        IReadOnlyList<T> rows,
        HashSet<Guid>? billingIds,
        Func<T, Guid> billingId)
    {
        if (billingIds is null)
            return rows.ToList();

        return rows.Where(r => billingIds.Contains(billingId(r))).ToList();
    }
}