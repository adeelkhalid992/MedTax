using FluentValidation;
using MedTax.Application.Abstractions.Persistence;
using MedTax.Domain.Entities;
using MedTax.SharedKernel.Abstractions;

namespace MedTax.Application.Billing;

public sealed record UpdateBillingDraftCommand(
    Guid Id,
    Guid PatientId,
    Guid OutletId,
    IReadOnlyList<CreateBillingLineDto> Lines,
    string RowVersion);

public sealed class UpdateBillingDraftHandler(
    ITenantContext tenantContext,
    IPatientRepository patients,
    IOutletRepository outlets,
    IBillingRepository billings,
    IValidator<UpdateBillingDraftCommand> validator)
{
    public async Task<BillingInvoice> HandleAsync(UpdateBillingDraftCommand command, CancellationToken ct)
    {
        if (tenantContext.TenantId is not Guid tenantId || tenantContext.UserId is not Guid userId)
            throw new InvalidOperationException("auth_required");

        await validator.ValidateAndThrowAsync(command, ct);
        var existing = await billings.GetByIdAsync(tenantId, command.Id, ct)
            ?? throw new InvalidOperationException("billing_not_found");
        if (existing.LifecycleStatus != InvoiceLifecycleStatus.Draft)
            throw new InvalidOperationException("billing_not_draft");

        var (_, patient) = await BillingDraftWriter.LoadPatientOutletAsync(
            tenantContext, patients, outlets, command.PatientId, command.OutletId, ct);
        var inputs = BillingDraftWriter.ToInputs(command.Lines);
        var billing = BillingDraftWriter.BuildDraftEntity(
            tenantId,
            userId,
            command.OutletId,
            patient,
            inputs,
            existing.Id,
            existing.InvoiceNumber,
            existing.CreatedByUserId);
        var expected = BillingRowVersion.FromBase64(command.RowVersion);
        await billings.UpdateDraftAsync(tenantId, billing, expected, ct);
        return await billings.GetByIdAsync(tenantId, billing.Id, ct) ?? billing;
    }
}