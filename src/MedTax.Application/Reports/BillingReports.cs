using MedTax.Application.Abstractions.Persistence;
using MedTax.Application.Billing;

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
        CancellationToken ct)
    {
        if (outletId is Guid oid && await outlets.GetAsync(tenantId, oid, ct) is null)
            return [];

        if (patientId is Guid pid && await patients.GetByIdAsync(tenantId, pid, ct) is null)
            return [];

        var invoices = await billings.ListLedgerAsync(tenantId, from, to, outletId, patientId, search, ct);
        if (invoices.Count == 0)
            return [];

        var patientIds = invoices.Select(b => b.PatientId).Distinct().ToList();
        var patientMap = await patients.GetByIdsAsync(tenantId, patientIds, ct);
        var outletList = await outlets.ListAsync(tenantId, includeInactive: true, ct);
        var outletMap = outletList.ToDictionary(o => o.Id, o => o.Name);
        var billingIds = invoices.Select(b => b.Id).ToList();
        var fiscalErrors = await fiscal.GetLatestFailedErrorMessagesAsync(tenantId, billingIds, ct);

        var rows = new List<BillingLedgerRow>(invoices.Count);
        foreach (var b in invoices)
        {
            patientMap.TryGetValue(b.PatientId, out var patient);
            outletMap.TryGetValue(b.OutletId, out var outletName);
            var credits = await creditNotes.ListByOriginalBillingIdAsync(tenantId, b.Id, ct);
            var creditedByLine = CreditNoteRemaining.SumCreditedQuantities(credits);
            bool? invoicePraFailed = null;
            string? provincialError = null;
            if (b.TaxAmount > 0)
            {
                var praInvoice = await provincial.GetLatestForBillingAsync(tenantId, b.Id, ct);
                if (praInvoice is not null && praInvoice.Rail.Equals("PRA", StringComparison.Ordinal))
                {
                    invoicePraFailed = !praInvoice.Success;
                    if (invoicePraFailed == true)
                        provincialError = praInvoice.ErrorMessage;
                }
            }

            var latestCredit = credits
                .OrderByDescending(c => c.CreditNoteDate)
                .ThenByDescending(c => c.CreditNoteNumber)
                .FirstOrDefault();
            var creditNotePraApplicable = latestCredit is not null && latestCredit.TaxAmount > 0;
            bool? creditNotePraFailed = null;
            if (creditNotePraApplicable && latestCredit is not null)
            {
                var praCredit = await provincial.GetLatestForBillingAsync(tenantId, latestCredit.Id, ct);
                if (praCredit is not null && praCredit.Rail.Equals("PRA-CREDIT", StringComparison.Ordinal))
                {
                    creditNotePraFailed = !praCredit.Success;
                    if (creditNotePraFailed == true && provincialError is null)
                        provincialError = praCredit.ErrorMessage;
                }
            }

            fiscalErrors.TryGetValue(b.Id, out var fiscalError);

            rows.Add(new BillingLedgerRow(
                b.Id,
                b.InvoiceNumber,
                b.InvoiceDate,
                outletName ?? "—",
                b.PatientId,
                patient?.Name ?? "—",
                patient?.MrNumber ?? "—",
                b.Subtotal,
                b.TaxAmount,
                b.GrandTotal,
                b.FiscalStatus,
                b.FbrIrn,
                credits.Count,
                credits.Sum(c => c.GrandTotal),
                CreditNoteRemaining.HasRemaining(b, creditedByLine),
                invoicePraFailed,
                creditNotePraApplicable,
                creditNotePraFailed,
                latestCredit?.FiscalStatus,
                fiscalError,
                provincialError));
        }

        return rows;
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