using System.Text.Json;
using MedTax.Application.Abstractions.Persistence;
using MedTax.Domain.Entities;
using Pakistan.Fiscal.Core.Contracts;
using Pakistan.Fiscal.Core.Mapping;
using Pakistan.Fiscal.Core.Pral;
using Pakistan.Fiscal.Core.Validation;

namespace MedTax.Application.Fiscal;

public sealed class ProcessFiscalCreditPostHandler(
    IBillingRepository billings,
    ICreditNoteRepository creditNotes,
    IPatientRepository patients,
    ITenantRepository tenants,
    IFiscalSubmissionRepository submissions,
    IPralDiClient pralClient,
    IMedicalDiMapper mapper)
{
    public async Task HandleAsync(Guid tenantId, Guid creditNoteId, CancellationToken ct)
    {
        var credit = await creditNotes.GetByIdAsync(tenantId, creditNoteId, ct)
            ?? throw new InvalidOperationException("credit_note_not_found");
        if (credit.FiscalStatus == FiscalStatus.Posted)
            return;

        var original = await billings.GetByIdAsync(tenantId, credit.OriginalBillingId, ct)
            ?? throw new InvalidOperationException("billing_not_found");
        if (string.IsNullOrWhiteSpace(original.FbrIrn))
        {
            await creditNotes.UpdateFiscalAsync(tenantId, creditNoteId, FiscalStatus.Failed, null, ct);
            await submissions.AddAsync(
                tenantId,
                creditNoteId,
                "{}",
                null,
                false,
                null,
                "fbr_ref_irn_missing",
                credit.CreditNoteNumber,
                ct);
            return;
        }

        var patient = await patients.GetByIdAsync(tenantId, original.PatientId, ct)
            ?? throw new InvalidOperationException("patient_not_found");
        var tenant = await tenants.GetAsync(tenantId, ct)
            ?? throw new InvalidOperationException("tenant_not_found");

        var token = tenant.UseSandbox ? tenant.FbrBearerTokenSandbox : tenant.FbrBearerTokenProduction;
        if (string.IsNullOrWhiteSpace(token))
        {
            await creditNotes.UpdateFiscalAsync(tenantId, creditNoteId, FiscalStatus.Failed, null, ct);
            await submissions.AddAsync(
                tenantId,
                creditNoteId,
                "{}",
                null,
                false,
                null,
                "fbr_token_missing",
                credit.CreditNoteNumber,
                ct);
            return;
        }

        var sellerReg = FieldNormalizer.ToFbrRegistrationNumber(tenant.NtnOrCnic, null);
        var buyerReg = FieldNormalizer.ToFbrRegistrationNumber(null, patient.CnicDigits);
        var document = new FiscalDocument(
            "Credit Note",
            credit.CreditNoteDate,
            new FiscalParty(sellerReg, tenant.Name, tenant.Province, tenant.Address, "Registered"),
            new FiscalParty(buyerReg, patient.Name, patient.Province, patient.District, "Unregistered"),
            credit.Lines.Select(l => new FiscalLine(
                l.HsCode ?? "998314",
                l.Description,
                l.Quantity,
                "Numbers, pieces, units",
                l.Rate,
                l.Amount,
                l.TaxAmount,
                "Standard Rate",
                l.LineType)).ToList(),
            tenant.UseSandbox ? "SN009" : null,
            original.FbrIrn);

        var payload = mapper.Map(document);
        var env = tenant.UseSandbox ? FiscalEnvironmentMode.Sandbox : FiscalEnvironmentMode.Production;
        var result = await pralClient.SubmitInvoiceAsync(env, token, payload, ct);
        var requestJson = JsonSerializer.Serialize(payload);

        await submissions.AddAsync(
            tenantId,
            creditNoteId,
            requestJson,
            result.RawResponse,
            result.Success,
            result.Irn,
            result.ErrorMessage,
            credit.CreditNoteNumber,
            ct);

        await creditNotes.UpdateFiscalAsync(
            tenantId,
            creditNoteId,
            result.Success ? FiscalStatus.Posted : FiscalStatus.Failed,
            result.Irn,
            ct);
    }
}