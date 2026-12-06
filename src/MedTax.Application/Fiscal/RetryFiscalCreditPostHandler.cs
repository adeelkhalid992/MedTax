using System.Text.Json;
using MedTax.Application.Abstractions.Persistence;
using MedTax.Domain.Entities;
using MedTax.SharedKernel.Abstractions;

namespace MedTax.Application.Fiscal;

public sealed class RetryFiscalCreditPostHandler(
    ITenantContext tenantContext,
    IBillingRepository billings,
    ICreditNoteRepository creditNotes,
    IOutboxRepository outbox)
{
    public async Task HandleAsync(Guid billingId, CancellationToken ct)
    {
        if (tenantContext.TenantId is not Guid tenantId)
            throw new InvalidOperationException("tenant_required");

        if (await billings.GetByIdAsync(tenantId, billingId, ct) is null)
            throw new InvalidOperationException("billing_not_found");

        var credits = await creditNotes.ListByOriginalBillingIdAsync(tenantId, billingId, ct);
        var credit = credits
            .Where(c => c.FiscalStatus == FiscalStatus.Failed)
            .OrderByDescending(c => c.CreditNoteDate)
            .FirstOrDefault()
            ?? throw new InvalidOperationException("credit_note_not_found");

        if (credit.FiscalStatus == FiscalStatus.Posted)
            throw new InvalidOperationException("fiscal_already_posted");

        if (credit.FiscalStatus == FiscalStatus.NotRequired)
            throw new InvalidOperationException("fiscal_not_applicable");

        if (credit.FiscalStatus != FiscalStatus.Failed)
            throw new InvalidOperationException("fiscal_not_retryable");

        await creditNotes.UpdateFiscalAsync(tenantId, credit.Id, FiscalStatus.Pending, null, ct);
        var payload = JsonSerializer.Serialize(new { CreditNoteId = credit.Id, TenantId = tenantId });
        await outbox.EnqueueAsync(tenantId, "FiscalCreditPost", payload, ct);
    }
}