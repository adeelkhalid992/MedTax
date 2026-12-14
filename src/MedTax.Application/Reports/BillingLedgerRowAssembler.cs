using MedTax.Application.Abstractions.Persistence;
using MedTax.Application.Billing;
using MedTax.Domain.Entities;

namespace MedTax.Application.Reports;

internal static class BillingLedgerRowAssembler
{
    public static async Task<IReadOnlyList<BillingLedgerRow>> BuildAsync(
        Guid tenantId,
        IReadOnlyList<BillingInvoice> invoices,
        IPatientRepository patients,
        IOutletRepository outlets,
        ICreditNoteRepository creditNotes,
        IProvincialSubmissionRepository provincial,
        IFiscalSubmissionRepository fiscal,
        CancellationToken ct)
    {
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
                b.LifecycleStatus,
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