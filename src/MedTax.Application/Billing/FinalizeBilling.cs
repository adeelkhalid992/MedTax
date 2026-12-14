using FluentValidation;
using MedTax.Application.Abstractions.Persistence;
using MedTax.Domain.Entities;
using MedTax.SharedKernel.Abstractions;

namespace MedTax.Application.Billing;

public sealed record FinalizeBillingCommand(
    Guid Id,
    bool SubmitToFbr,
    bool SubmitToProvincial = true,
    DateOnly? InvoiceDate = null);

public sealed class FinalizeBillingHandler(
    ITenantContext tenantContext,
    IPatientRepository patients,
    IBillingRepository billings,
    IOutboxRepository outbox,
    IValidator<FinalizeBillingCommand> validator)
{
    public async Task<BillingInvoice> HandleAsync(FinalizeBillingCommand command, CancellationToken ct)
    {
        if (tenantContext.TenantId is not Guid tenantId || tenantContext.UserId is not Guid userId)
            throw new InvalidOperationException("auth_required");

        await validator.ValidateAndThrowAsync(command, ct);
        var existing = await billings.GetByIdAsync(tenantId, command.Id, ct)
            ?? throw new InvalidOperationException("billing_not_found");

        if (existing.LifecycleStatus == InvoiceLifecycleStatus.Finalized)
            return existing;

        if (existing.LifecycleStatus != InvoiceLifecycleStatus.Draft)
            throw new InvalidOperationException("billing_not_draft");

        var patient = await patients.GetByIdAsync(tenantId, existing.PatientId, ct)
            ?? throw new InvalidOperationException("patient_not_found");

        var invoiceDate = command.InvoiceDate ?? Common.BusinessCalendar.TodayInPakistan();
        var fiscalStatus = BillingCalculations.RequiresFbrPosting(existing.GrandTotal)
            ? FiscalStatus.Pending
            : FiscalStatus.NotRequired;

        existing.InvoiceNumber = $"INV-{DateTime.UtcNow:yyMMddHHmmss}";
        existing.InvoiceDate = invoiceDate;
        existing.FiscalStatus = fiscalStatus;
        existing.LifecycleStatus = InvoiceLifecycleStatus.Finalized;
        existing.UpdatedByUserId = userId;
        existing.UpdatedAtUtc = DateTime.UtcNow;

        await billings.FinalizeDraftAsync(tenantId, existing, ct);
        var finalized = await billings.GetByIdAsync(tenantId, existing.Id, ct) ?? existing;

        await BillingFiscalEnqueue.EnqueueIfNeededAsync(
            tenantId,
            finalized,
            patient.Province,
            command.SubmitToFbr,
            command.SubmitToProvincial,
            outbox,
            ct);

        return finalized;
    }
}