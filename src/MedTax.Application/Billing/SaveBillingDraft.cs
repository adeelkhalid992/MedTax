using FluentValidation;
using MedTax.Application.Abstractions.Persistence;
using MedTax.Domain.Entities;
using MedTax.SharedKernel.Abstractions;

namespace MedTax.Application.Billing;

public sealed record SaveBillingDraftCommand(
    Guid PatientId,
    Guid OutletId,
    IReadOnlyList<CreateBillingLineDto> Lines);

public sealed class SaveBillingDraftHandler(
    ITenantContext tenantContext,
    IPatientRepository patients,
    IOutletRepository outlets,
    IBillingRepository billings,
    IValidator<SaveBillingDraftCommand> validator)
{
    public async Task<BillingInvoice> HandleAsync(SaveBillingDraftCommand command, CancellationToken ct)
    {
        if (tenantContext.TenantId is not Guid tenantId || tenantContext.UserId is not Guid userId)
            throw new InvalidOperationException("auth_required");

        await validator.ValidateAndThrowAsync(command, ct);
        var (_, patient) = await BillingDraftWriter.LoadPatientOutletAsync(
            tenantContext, patients, outlets, command.PatientId, command.OutletId, ct);
        var inputs = BillingDraftWriter.ToInputs(command.Lines);
        var id = Guid.NewGuid();
        var invoiceNumber = $"DRAFT-{id.ToString("N")[..8].ToUpperInvariant()}";
        var billing = BillingDraftWriter.BuildDraftEntity(
            tenantId, userId, command.OutletId, patient, inputs, id, invoiceNumber, createdByUserId: userId);
        return await billings.CreateAsync(billing, ct);
    }
}