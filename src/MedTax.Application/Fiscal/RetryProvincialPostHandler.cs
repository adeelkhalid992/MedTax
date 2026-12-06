using System.Text.Json;
using MedTax.Application.Abstractions.Persistence;
using MedTax.SharedKernel.Abstractions;

namespace MedTax.Application.Fiscal;

public sealed class RetryProvincialPostHandler(
    ITenantContext tenantContext,
    IBillingRepository billings,
    IPatientRepository patients,
    IProvincialSubmissionRepository provincial,
    IOutboxRepository outbox)
{
    public async Task HandleAsync(Guid billingId, CancellationToken ct)
    {
        if (tenantContext.TenantId is not Guid tenantId)
            throw new InvalidOperationException("tenant_required");

        var billing = await billings.GetByIdAsync(tenantId, billingId, ct)
            ?? throw new InvalidOperationException("billing_not_found");

        if (billing.TaxAmount <= 0)
            throw new InvalidOperationException("provincial_not_applicable");

        var patient = await patients.GetByIdAsync(tenantId, billing.PatientId, ct)
            ?? throw new InvalidOperationException("patient_not_found");

        if (!patient.Province.Equals("Punjab", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("provincial_not_applicable");

        var latest = await provincial.GetLatestForBillingAsync(tenantId, billingId, ct);
        if (latest is null)
            throw new InvalidOperationException("provincial_not_retryable");

        if (latest.Success)
            throw new InvalidOperationException("provincial_already_posted");

        var payload = JsonSerializer.Serialize(new { BillingId = billingId, TenantId = tenantId });
        await outbox.EnqueueAsync(tenantId, "ProvincialPost", payload, ct);
    }
}