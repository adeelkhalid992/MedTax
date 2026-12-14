using System.Text.Json;
using MedTax.Application.Abstractions.Persistence;
using MedTax.Domain.Entities;
using MedTax.SharedKernel.Abstractions;
using Pakistan.Fiscal.Core.Validation;

namespace MedTax.Application.Billing;

public sealed record CreateCreditNoteCommand(
    Guid OriginalBillingId,
    string Reason,
    IReadOnlyList<CreditNoteLineSelection>? Lines = null);

public sealed class CreateCreditNoteHandler(
    ITenantContext tenant,
    IBillingRepository billings,
    IPatientRepository patients,
    ICreditNoteRepository creditNotes,
    IOutboxRepository outbox)
{
    public async Task<CreditNote> HandleAsync(CreateCreditNoteCommand command, CancellationToken ct)
    {
        if (tenant.TenantId is not Guid tenantId || tenant.UserId is not Guid userId)
            throw new InvalidOperationException("auth_required");

        var reason = command.Reason.Trim();
        if (string.IsNullOrWhiteSpace(reason))
            throw new InvalidOperationException("credit_reason_required");
        if (reason.Length > FieldLimits.CreditNoteReasonMax)
            throw new InvalidOperationException("credit_reason_too_long");

        var original = await billings.GetByIdAsync(tenantId, command.OriginalBillingId, ct)
            ?? throw new InvalidOperationException("billing_not_found");
        if (original.LifecycleStatus != InvoiceLifecycleStatus.Finalized)
            throw new InvalidOperationException("billing_is_draft");

        var priorCredits = await creditNotes.ListByOriginalBillingIdAsync(tenantId, original.Id, ct);
        var creditedByLine = CreditNoteRemaining.SumCreditedQuantities(priorCredits);
        if (!CreditNoteRemaining.HasRemaining(original, creditedByLine))
            throw new InvalidOperationException("credit_nothing_remaining");

        var (lines, subtotal, taxAmount, grandTotal) = CreditNoteLines.Build(original, command.Lines, creditedByLine);

        var requiresFbr = BillingCalculations.RequiresFbrPosting(original.GrandTotal);
        var fiscalStatus = requiresFbr
            ? (original.FiscalStatus == FiscalStatus.Posted && !string.IsNullOrWhiteSpace(original.FbrIrn)
                ? FiscalStatus.Pending
                : FiscalStatus.NotRequired)
            : FiscalStatus.NotRequired;

        var credit = new CreditNote
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            OriginalBillingId = original.Id,
            CreatedByUserId = userId,
            CreditNoteNumber = $"CN-{DateTime.UtcNow:yyMMddHHmmss}",
            CreditNoteDate = Common.BusinessCalendar.TodayInPakistan(),
            Reason = reason,
            Subtotal = subtotal,
            TaxAmount = taxAmount,
            GrandTotal = grandTotal,
            FiscalStatus = fiscalStatus,
            Lines = lines,
        };

        var created = await creditNotes.CreateAsync(credit, ct);

        if (fiscalStatus == FiscalStatus.Pending)
        {
            var payload = JsonSerializer.Serialize(new { CreditNoteId = created.Id, TenantId = tenantId });
            await outbox.EnqueueAsync(tenantId, "FiscalCreditPost", payload, ct);
        }

        if (taxAmount > 0)
        {
            var patient = await patients.GetByIdAsync(tenantId, original.PatientId, ct);
            if (patient?.Province.Equals("Punjab", StringComparison.OrdinalIgnoreCase) == true
                && original.TaxAmount > 0)
            {
                var payload = JsonSerializer.Serialize(new { CreditNoteId = created.Id, TenantId = tenantId });
                await outbox.EnqueueAsync(tenantId, "ProvincialCreditPost", payload, ct);
            }
        }

        return created;
    }
}