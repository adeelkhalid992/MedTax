using System.Text.Json;
using MedTax.Application.Abstractions.Persistence;
using MedTax.Domain.Entities;
using MedTax.SharedKernel.Abstractions;

namespace MedTax.Application.Fiscal;

public sealed class RetryProvincialCreditPostHandler(
    ITenantContext tenantContext,
    IBillingRepository billings,
    ICreditNoteRepository creditNotes,
    IProvincialSubmissionRepository provincial,
    IOutboxRepository outbox)
{
    public async Task HandleAsync(Guid billingId, CancellationToken ct)
    {
        if (tenantContext.TenantId is not Guid tenantId)
            throw new InvalidOperationException("tenant_required");

        if (await billings.GetByIdAsync(tenantId, billingId, ct) is null)
            throw new InvalidOperationException("billing_not_found");

        var credits = await creditNotes.ListByOriginalBillingIdAsync(tenantId, billingId, ct);
        CreditNote? credit = null;
        foreach (var candidate in credits.OrderByDescending(c => c.CreditNoteDate))
        {
            var praSubmission = await provincial.GetLatestForBillingAsync(tenantId, candidate.Id, ct);
            if (praSubmission is { Rail: "PRA-CREDIT", Success: false })
            {
                credit = candidate;
                break;
            }
        }

        if (credit is null)
            throw new InvalidOperationException("credit_note_not_found");

        if (credit.TaxAmount <= 0)
            throw new InvalidOperationException("provincial_not_applicable");

        var payload = JsonSerializer.Serialize(new { CreditNoteId = credit.Id, TenantId = tenantId });
        await outbox.EnqueueAsync(tenantId, "ProvincialCreditPost", payload, ct);
    }
}