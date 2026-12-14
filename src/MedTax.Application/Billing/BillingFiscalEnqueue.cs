using System.Text.Json;
using MedTax.Application.Abstractions.Persistence;
using MedTax.Domain.Entities;

namespace MedTax.Application.Billing;

internal static class BillingFiscalEnqueue
{
    public static async Task EnqueueIfNeededAsync(
        Guid tenantId,
        BillingInvoice billing,
        string patientProvince,
        bool submitToFbr,
        bool submitToProvincial,
        IOutboxRepository outbox,
        CancellationToken ct)
    {
        if (billing.LifecycleStatus != InvoiceLifecycleStatus.Finalized)
            return;

        if (submitToFbr && billing.FiscalStatus == FiscalStatus.Pending)
        {
            var payload = JsonSerializer.Serialize(new { BillingId = billing.Id, TenantId = tenantId });
            await outbox.EnqueueAsync(tenantId, "FiscalPost", payload, ct);
        }

        if (submitToProvincial && billing.TaxAmount > 0
            && patientProvince.Equals("Punjab", StringComparison.OrdinalIgnoreCase))
        {
            var payload = JsonSerializer.Serialize(new { BillingId = billing.Id, TenantId = tenantId });
            await outbox.EnqueueAsync(tenantId, "ProvincialPost", payload, ct);
        }
    }
}