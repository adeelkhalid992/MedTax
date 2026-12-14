using MedTax.Application.Abstractions.Persistence;
using MedTax.Domain.Entities;

namespace MedTax.Application.Billing;

public sealed record BillingDetailLineDto(
    Guid Id,
    string Description,
    int Quantity,
    decimal Rate,
    decimal Amount,
    decimal TaxRatePercent,
    decimal TaxAmount,
    string HsCode,
    int CreditRemainingQuantity);

public sealed record BillingDetailDto(
    Guid Id,
    string InvoiceNumber,
    DateOnly? InvoiceDate,
    InvoiceLifecycleStatus LifecycleStatus,
    DateTime UpdatedAtUtc,
    string? RowVersion,
    Guid PatientId,
    string PatientName,
    string MrNumber,
    decimal Subtotal,
    decimal TaxAmount,
    decimal GrandTotal,
    FiscalStatus FiscalStatus,
    string? FbrIrn,
    bool? InvoicePraFailed,
    bool HasCreditNote,
    int CreditNoteCount,
    decimal TotalCreditedGrandTotal,
    bool CanIssueMoreCredit,
    string? CreditNoteNumber,
    decimal? CreditNoteSubtotal,
    decimal? CreditNoteTaxAmount,
    decimal? CreditNoteGrandTotal,
    FiscalStatus? CreditNoteFiscalStatus,
    bool? CreditNotePraFailed,
    IReadOnlyList<BillingDetailLineDto> Lines);

public sealed class GetBillingDetailHandler(
    IBillingRepository billings,
    IPatientRepository patients,
    ICreditNoteRepository creditNotes,
    IProvincialSubmissionRepository provincial)
{
    public async Task<BillingDetailDto?> HandleAsync(Guid tenantId, Guid id, CancellationToken ct)
    {
        var billing = await billings.GetByIdAsync(tenantId, id, ct);
        if (billing is null)
            return null;

        var patient = await patients.GetByIdAsync(tenantId, billing.PatientId, ct);
        var credits = await creditNotes.ListByOriginalBillingIdAsync(tenantId, billing.Id, ct);
        var creditedByLine = CreditNoteRemaining.SumCreditedQuantities(credits);
        var lines = billing.Lines.Select(l => new BillingDetailLineDto(
            l.Id,
            l.Description,
            l.Quantity,
            l.Rate,
            l.Amount,
            l.TaxRatePercent,
            l.TaxAmount,
            l.HsCode ?? "",
            Math.Max(0, l.Quantity - creditedByLine.GetValueOrDefault(l.Id)))).ToList();

        bool? invoicePraFailed = null;
        if (billing.TaxAmount > 0)
        {
            var praInvoice = await provincial.GetLatestForBillingAsync(tenantId, billing.Id, ct);
            if (praInvoice is not null && praInvoice.Rail.Equals("PRA", StringComparison.Ordinal))
                invoicePraFailed = !praInvoice.Success;
        }

        var latest = credits.OrderByDescending(c => c.CreditNoteDate).ThenByDescending(c => c.CreditNoteNumber).FirstOrDefault();
        bool? creditNotePraFailed = null;
        if (latest is not null && latest.TaxAmount > 0)
        {
            var praCredit = await provincial.GetLatestForBillingAsync(tenantId, latest.Id, ct);
            if (praCredit is not null && praCredit.Rail.Equals("PRA-CREDIT", StringComparison.Ordinal))
                creditNotePraFailed = !praCredit.Success;
        }

        return new BillingDetailDto(
            billing.Id,
            billing.InvoiceNumber,
            billing.InvoiceDate,
            billing.LifecycleStatus,
            billing.UpdatedAtUtc,
            billing.RowVersion.Length > 0 ? BillingRowVersion.ToBase64(billing.RowVersion) : null,
            billing.PatientId,
            patient?.Name ?? "—",
            patient?.MrNumber ?? "—",
            billing.Subtotal,
            billing.TaxAmount,
            billing.GrandTotal,
            billing.FiscalStatus,
            billing.FbrIrn,
            invoicePraFailed,
            credits.Count > 0,
            credits.Count,
            credits.Sum(c => c.GrandTotal),
            CreditNoteRemaining.HasRemaining(billing, creditedByLine),
            latest?.CreditNoteNumber,
            latest?.Subtotal,
            latest?.TaxAmount,
            latest?.GrandTotal,
            latest?.FiscalStatus,
            creditNotePraFailed,
            lines);
    }
}