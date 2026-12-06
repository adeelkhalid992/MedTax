using System.Text.Json;
using MedTax.Application.Abstractions.Persistence;
using MedTax.Application.Billing;
using MedTax.Domain.Entities;
using MedTax.SharedKernel.Abstractions;

namespace MedTax.Application.Fiscal;

public sealed class RetryFiscalPostHandler(
    ITenantContext tenantContext,
    IBillingRepository billings,
    IOutboxRepository outbox)
{
    public async Task HandleAsync(Guid billingId, CancellationToken ct)
    {
        if (tenantContext.TenantId is not Guid tenantId)
            throw new InvalidOperationException("tenant_required");

        var billing = await billings.GetByIdAsync(tenantId, billingId, ct)
            ?? throw new InvalidOperationException("billing_not_found");

        if (billing.FiscalStatus == FiscalStatus.Posted)
            throw new InvalidOperationException("fiscal_already_posted");

        if (billing.FiscalStatus == FiscalStatus.NotRequired
            || !BillingCalculations.RequiresFbrPosting(billing.GrandTotal))
            throw new InvalidOperationException("fiscal_not_applicable");

        if (billing.FiscalStatus != FiscalStatus.Failed)
            throw new InvalidOperationException("fiscal_not_retryable");

        await billings.UpdateFiscalAsync(tenantId, billingId, FiscalStatus.Pending, null, ct);
        var payload = JsonSerializer.Serialize(new { BillingId = billingId, TenantId = tenantId });
        await outbox.EnqueueAsync(tenantId, "FiscalPost", payload, ct);
    }
}