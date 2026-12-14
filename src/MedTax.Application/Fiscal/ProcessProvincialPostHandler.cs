using System.Text.Json;
using MedTax.Application.Abstractions.Persistence;
using MedTax.Application.Abstractions.Provincial;
using MedTax.Domain.Entities;

namespace MedTax.Application.Fiscal;

public sealed class ProcessProvincialPostHandler(
    IBillingRepository billings,
    IPatientRepository patients,
    ITenantRepository tenants,
    IProvincialSubmissionRepository submissions,
    IProvincialFiscalClient praClient)
{
    public async Task HandleAsync(Guid tenantId, Guid billingId, CancellationToken ct)
    {
        var billing = await billings.GetByIdAsync(tenantId, billingId, ct)
            ?? throw new InvalidOperationException("billing_not_found");
        if (billing.TaxAmount <= 0)
            return;
        if (billing.LifecycleStatus != InvoiceLifecycleStatus.Finalized)
            return;
        if (billing.InvoiceDate is not DateOnly invoiceDate)
            return;

        var patient = await patients.GetByIdAsync(tenantId, billing.PatientId, ct)
            ?? throw new InvalidOperationException("patient_not_found");
        if (!patient.Province.Equals("Punjab", StringComparison.OrdinalIgnoreCase))
            return;

        var tenant = await tenants.GetAsync(tenantId, ct)
            ?? throw new InvalidOperationException("tenant_not_found");

        var taxable = billing.Subtotal;
        var description = billing.Lines.FirstOrDefault(l => l.TaxAmount > 0)?.Description
            ?? billing.Lines.FirstOrDefault()?.Description
            ?? "Medical services";

        var taxedLine = billing.Lines.FirstOrDefault(l => l.TaxAmount > 0) ?? billing.Lines.First();
        var invoice = new ProvincialServiceInvoice(
            billing.InvoiceNumber,
            invoiceDate,
            tenant.NtnOrCnic,
            tenant.Name,
            patient.Name,
            taxable,
            taxedLine.TaxRatePercent,
            billing.TaxAmount,
            description);

        var apiKey = Environment.GetEnvironmentVariable("PRA_EIMS_API_KEY");
        var result = await praClient.SubmitPunjabPraInvoiceAsync(invoice, apiKey, ct);
        var requestJson = JsonSerializer.Serialize(invoice);

        await submissions.AddAsync(
            tenantId,
            billingId,
            "PRA",
            requestJson,
            result.RawResponse,
            result.Success,
            result.ReferenceNo,
            result.ErrorMessage,
            ct);
    }
}