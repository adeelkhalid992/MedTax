using MedTax.Application.Abstractions.Persistence;
using MedTax.Domain.Entities;
using MedTax.SharedKernel.Abstractions;

namespace MedTax.Application.Billing;

public sealed record DeleteBillingDraftCommand(Guid Id);

public sealed class DeleteBillingDraftHandler(
    ITenantContext tenantContext,
    IBillingRepository billings)
{
    public async Task HandleAsync(DeleteBillingDraftCommand command, CancellationToken ct)
    {
        if (tenantContext.TenantId is not Guid tenantId)
            throw new InvalidOperationException("tenant_required");

        var existing = await billings.GetByIdAsync(tenantId, command.Id, ct);
        if (existing is null)
            throw new InvalidOperationException("billing_not_found");
        if (existing.LifecycleStatus != InvoiceLifecycleStatus.Draft)
            throw new InvalidOperationException("billing_not_draft");

        await billings.DeleteDraftAsync(tenantId, command.Id, ct);
    }
}