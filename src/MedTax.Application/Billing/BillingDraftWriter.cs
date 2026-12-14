using MedTax.Application.Abstractions.Persistence;
using MedTax.Domain.Entities;
using MedTax.SharedKernel.Abstractions;
using Patient = MedTax.Domain.Entities.Patient;

namespace MedTax.Application.Billing;

internal static class BillingDraftWriter
{
    public static async Task<(Guid TenantId, Patient Patient)> LoadPatientOutletAsync(
        ITenantContext tenantContext,
        IPatientRepository patients,
        IOutletRepository outlets,
        Guid patientId,
        Guid outletId,
        CancellationToken ct)
    {
        if (tenantContext.TenantId is not Guid tenantId)
            throw new InvalidOperationException("tenant_required");

        var patient = await patients.GetByIdAsync(tenantId, patientId, ct)
            ?? throw new InvalidOperationException("patient_not_found");
        if (await outlets.GetAsync(tenantId, outletId, ct) is null)
            throw new InvalidOperationException("outlet_not_found");
        return (tenantId, patient);
    }

    public static List<BillingLineInput> ToInputs(IReadOnlyList<CreateBillingLineDto> lines) =>
        lines.Select(l => new BillingLineInput(l.Description, l.Quantity, l.Rate, l.HsCode, l.LineType)).ToList();

    public static BillingInvoice BuildDraftEntity(
        Guid tenantId,
        Guid userId,
        Guid outletId,
        Patient patient,
        IReadOnlyList<BillingLineInput> inputs,
        Guid id,
        string invoiceNumber,
        Guid? createdByUserId)
    {
        var (subtotal, tax, grand) = BillingCalculations.Compute(inputs, patient.Province);

        return new BillingInvoice
        {
            Id = id,
            TenantId = tenantId,
            OutletId = outletId,
            PatientId = patient.Id,
            InvoiceNumber = invoiceNumber,
            InvoiceDate = null,
            Subtotal = subtotal,
            TaxAmount = tax,
            GrandTotal = grand,
            FiscalStatus = FiscalStatus.NotRequired,
            LifecycleStatus = InvoiceLifecycleStatus.Draft,
            CreatedByUserId = createdByUserId ?? userId,
            UpdatedByUserId = userId,
            UpdatedAtUtc = DateTime.UtcNow,
            Lines = BillingLineFactory.BuildLines(inputs, patient.Province),
        };
    }
}