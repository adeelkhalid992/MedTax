using MedTax.Application.Abstractions.Persistence;
using MedTax.Domain.Entities;
using MedTax.SharedKernel.Abstractions;

namespace MedTax.Application.Patients;

public sealed record PatientBillingSummaryDto(
    Guid Id,
    string InvoiceNumber,
    DateOnly InvoiceDate,
    decimal GrandTotal,
    FiscalStatus FiscalStatus);

public sealed class ListPatientBillingsHandler(
    ITenantContext tenantContext,
    IPatientRepository patients,
    IBillingRepository billings)
{
    public async Task<IReadOnlyList<PatientBillingSummaryDto>?> HandleAsync(
        Guid patientId,
        int limit,
        CancellationToken ct)
    {
        if (tenantContext.TenantId is not Guid tenantId)
            throw new InvalidOperationException("tenant_required");

        if (await patients.GetByIdAsync(tenantId, patientId, ct) is null)
            return null;

        var take = limit <= 0 ? 20 : Math.Min(limit, 100);
        var invoices = await billings.ListByPatientIdAsync(tenantId, patientId, take, ct);
        return invoices
            .Select(b => new PatientBillingSummaryDto(
                b.Id,
                b.InvoiceNumber,
                b.InvoiceDate ?? DateOnly.MinValue,
                b.GrandTotal,
                b.FiscalStatus))
            .ToList();
    }
}