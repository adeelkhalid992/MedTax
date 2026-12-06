using System.Text.Json;
using MedTax.Application.Abstractions.Persistence;
using MedTax.Application.Abstractions.Provincial;

namespace MedTax.Application.Fiscal;

public sealed class ProcessProvincialCreditPostHandler(
    IBillingRepository billings,
    ICreditNoteRepository creditNotes,
    IPatientRepository patients,
    ITenantRepository tenants,
    IProvincialSubmissionRepository submissions,
    IProvincialFiscalClient praClient)
{
    public async Task HandleAsync(Guid tenantId, Guid creditNoteId, CancellationToken ct)
    {
        var credit = await creditNotes.GetByIdAsync(tenantId, creditNoteId, ct)
            ?? throw new InvalidOperationException("credit_note_not_found");
        if (credit.TaxAmount <= 0)
            return;

        var original = await billings.GetByIdAsync(tenantId, credit.OriginalBillingId, ct)
            ?? throw new InvalidOperationException("billing_not_found");

        var patient = await patients.GetByIdAsync(tenantId, original.PatientId, ct)
            ?? throw new InvalidOperationException("patient_not_found");
        if (!patient.Province.Equals("Punjab", StringComparison.OrdinalIgnoreCase))
            return;

        var originalPra = await submissions.GetLatestForBillingAsync(tenantId, original.Id, ct);
        if (originalPra is not { Success: true })
        {
            await submissions.AddAsync(
                tenantId,
                creditNoteId,
                "PRA-CREDIT",
                "{}",
                null,
                false,
                null,
                "pra_original_not_posted",
                ct);
            return;
        }

        var tenant = await tenants.GetAsync(tenantId, ct)
            ?? throw new InvalidOperationException("tenant_not_found");

        var taxedLine = credit.Lines.FirstOrDefault(l => l.TaxAmount > 0) ?? credit.Lines.FirstOrDefault()
            ?? throw new InvalidOperationException("credit_lines_missing");

        var description = taxedLine.Description;
        var invoice = new ProvincialCreditInvoice(
            credit.CreditNoteNumber,
            credit.CreditNoteDate,
            original.InvoiceNumber,
            originalPra.ReferenceNo,
            tenant.NtnOrCnic,
            tenant.Name,
            patient.Name,
            credit.Subtotal,
            taxedLine.TaxRatePercent,
            credit.TaxAmount,
            description);

        var apiKey = Environment.GetEnvironmentVariable("PRA_EIMS_API_KEY");
        var result = await praClient.SubmitPunjabPraCreditAsync(invoice, apiKey, ct);
        var requestJson = JsonSerializer.Serialize(invoice);

        await submissions.AddAsync(
            tenantId,
            creditNoteId,
            "PRA-CREDIT",
            requestJson,
            result.RawResponse,
            result.Success,
            result.ReferenceNo,
            result.ErrorMessage,
            ct);
    }
}