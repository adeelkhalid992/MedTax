using MedTax.Application.Abstractions.Persistence;

namespace MedTax.Application.Reports;

public sealed class BillingLedgerHandler(
    IBillingRepository billings,
    IPatientRepository patients,
    IOutletRepository outlets,
    ICreditNoteRepository creditNotes,
    IProvincialSubmissionRepository provincial,
    IFiscalSubmissionRepository fiscal)
{
    public async Task<IReadOnlyList<BillingLedgerRow>> HandleAsync(
        Guid tenantId,
        DateOnly? from,
        DateOnly? to,
        Guid? outletId,
        Guid? patientId,
        string? search,
        bool includeDrafts,
        CancellationToken ct)
    {
        if (outletId is Guid oid && await outlets.GetAsync(tenantId, oid, ct) is null)
            return [];

        if (patientId is Guid pid && await patients.GetByIdAsync(tenantId, pid, ct) is null)
            return [];

        var invoices = await billings.ListLedgerAsync(tenantId, from, to, outletId, patientId, search, includeDrafts, ct);
        return await BillingLedgerRowAssembler.BuildAsync(
            tenantId,
            invoices,
            patients,
            outlets,
            creditNotes,
            provincial,
            fiscal,
            ct);
    }

    public async Task<BillingLedgerPage> HandlePageAsync(
        Guid tenantId,
        DateOnly? from,
        DateOnly? to,
        Guid? outletId,
        Guid? patientId,
        string? search,
        bool includeDrafts,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        if (BillingLedgerSearch.Normalize(search) is null)
            return new BillingLedgerPage([], 0, Math.Max(1, page), Math.Clamp(pageSize, 1, 100));

        if (outletId is Guid oid && await outlets.GetAsync(tenantId, oid, ct) is null)
            return new BillingLedgerPage([], 0, Math.Max(1, page), Math.Clamp(pageSize, 1, 100));

        if (patientId is Guid pid && await patients.GetByIdAsync(tenantId, pid, ct) is null)
            return new BillingLedgerPage([], 0, Math.Max(1, page), Math.Clamp(pageSize, 1, 100));

        var safePage = Math.Max(1, page);
        var safeSize = Math.Clamp(pageSize, 1, 100);
        var (invoices, totalCount) = await billings.ListLedgerPageAsync(
            tenantId,
            from,
            to,
            outletId,
            patientId,
            search,
            includeDrafts,
            safePage,
            safeSize,
            ct);

        var rows = await BillingLedgerRowAssembler.BuildAsync(
            tenantId,
            invoices,
            patients,
            outlets,
            creditNotes,
            provincial,
            fiscal,
            ct);

        return new BillingLedgerPage(rows, totalCount, safePage, safeSize);
    }
}

public sealed class FiscalLogHandler(IFiscalSubmissionRepository submissions)
{
    public Task<IReadOnlyList<FiscalSubmissionRow>> HandleAsync(
        Guid tenantId,
        DateOnly? from,
        DateOnly? to,
        CancellationToken ct) => submissions.ListAsync(tenantId, from, to, ct);
}