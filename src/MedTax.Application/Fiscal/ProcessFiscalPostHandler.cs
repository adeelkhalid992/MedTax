using System.Text.Json;
using MedTax.Application.Abstractions.Persistence;
using MedTax.Domain.Entities;
using Pakistan.Fiscal.Core.Contracts;
using Pakistan.Fiscal.Core.Mapping;
using Pakistan.Fiscal.Core.Pral;
using Pakistan.Fiscal.Core.Validation;

namespace MedTax.Application.Fiscal;

public sealed class ProcessFiscalPostHandler(
    IBillingRepository billings,
    IPatientRepository patients,
    ITenantRepository tenants,
    IFiscalSubmissionRepository submissions,
    IPralDiClient pralClient,
    IMedicalDiMapper mapper)
{
    public async Task HandleAsync(Guid tenantId, Guid billingId, CancellationToken ct)
    {
        var billing = await billings.GetByIdAsync(tenantId, billingId, ct)
            ?? throw new InvalidOperationException("billing_not_found");
        if (billing.FiscalStatus == FiscalStatus.Posted)
            return;
        if (billing.LifecycleStatus != InvoiceLifecycleStatus.Finalized)
            throw new InvalidOperationException("billing_is_draft");
        if (billing.InvoiceDate is not DateOnly invoiceDate)
            throw new InvalidOperationException("billing_invoice_date_required");

        var patient = await patients.GetByIdAsync(tenantId, billing.PatientId, ct)
            ?? throw new InvalidOperationException("patient_not_found");
        var tenant = await tenants.GetAsync(tenantId, ct)
            ?? throw new InvalidOperationException("tenant_not_found");

        var token = tenant.UseSandbox ? tenant.FbrBearerTokenSandbox : tenant.FbrBearerTokenProduction;
        if (string.IsNullOrWhiteSpace(token))
        {
            await billings.UpdateFiscalAsync(tenantId, billingId, FiscalStatus.Failed, null, ct);
            await submissions.AddAsync(tenantId, billingId, "{}", null, false, null, "fbr_token_missing", null, ct);
            return;
        }

        var sellerReg = FieldNormalizer.ToFbrRegistrationNumber(tenant.NtnOrCnic, null);
        var buyerReg = FieldNormalizer.ToFbrRegistrationNumber(null, patient.CnicDigits);
        var document = new FiscalDocument(
            "Sale Invoice",
            invoiceDate,
            new FiscalParty(sellerReg, tenant.Name, tenant.Province, tenant.Address, "Registered"),
            new FiscalParty(buyerReg, patient.Name, patient.Province, patient.District, "Unregistered"),
            billing.Lines.Select(l => new FiscalLine(
                l.HsCode ?? "998314",
                l.Description,
                l.Quantity,
                "Numbers, pieces, units",
                l.Rate,
                l.Amount,
                l.TaxAmount,
                "Standard Rate",
                l.LineType)).ToList(),
            tenant.UseSandbox ? "SN009" : null);

        var payload = mapper.Map(document);
        var env = tenant.UseSandbox ? FiscalEnvironmentMode.Sandbox : FiscalEnvironmentMode.Production;
        var result = await pralClient.SubmitInvoiceAsync(env, token, payload, ct);
        var requestJson = JsonSerializer.Serialize(payload);

        await submissions.AddAsync(
            tenantId,
            billingId,
            requestJson,
            result.RawResponse,
            result.Success,
            result.Irn,
            result.ErrorMessage,
            null,
            ct);

        await billings.UpdateFiscalAsync(
            tenantId,
            billingId,
            result.Success ? FiscalStatus.Posted : FiscalStatus.Failed,
            result.Irn,
            ct);
    }
}