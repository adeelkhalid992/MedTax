using FluentValidation;
using MedTax.Application.Abstractions.Persistence;
using MedTax.Domain.Entities;
using MedTax.SharedKernel.Abstractions;
using Pakistan.Fiscal.Core.Validation;

namespace MedTax.Application.Billing;

public sealed record CreateBillingLineDto(string Description, int Quantity, decimal Rate, string? HsCode, byte LineType = 1);

public sealed record CreateBillingCommand(
    Guid PatientId,
    Guid OutletId,
    DateOnly? InvoiceDate,
    IReadOnlyList<CreateBillingLineDto> Lines,
    bool SubmitToFbr,
    bool SubmitToProvincial = true);

public sealed class CreateBillingHandler(
    ITenantContext tenantContext,
    IPatientRepository patients,
    IOutletRepository outlets,
    IBillingRepository billings,
    IOutboxRepository outbox,
    IValidator<CreateBillingCommand> validator)
{
    public async Task<BillingInvoice> HandleAsync(CreateBillingCommand command, CancellationToken ct)
    {
        if (tenantContext.TenantId is not Guid tenantId)
            throw new InvalidOperationException("tenant_required");

        await validator.ValidateAndThrowAsync(command, ct);
        var patient = await patients.GetByIdAsync(tenantId, command.PatientId, ct)
            ?? throw new InvalidOperationException("patient_not_found");

        if (await outlets.GetAsync(tenantId, command.OutletId, ct) is null)
            throw new InvalidOperationException("outlet_not_found");

        var inputs = command.Lines.Select(l => new BillingLineInput(l.Description, l.Quantity, l.Rate, l.HsCode, l.LineType)).ToList();
        var (subtotal, tax, grand) = BillingCalculations.Compute(inputs, patient.Province);
        var lines = BillingLineFactory.BuildLines(inputs, patient.Province);

        var fiscalStatus = BillingCalculations.RequiresFbrPosting(grand)
            ? FiscalStatus.Pending
            : FiscalStatus.NotRequired;

        var billing = new BillingInvoice
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            OutletId = command.OutletId,
            PatientId = patient.Id,
            InvoiceNumber = $"INV-{DateTime.UtcNow:yyMMddHHmmss}",
            InvoiceDate = command.InvoiceDate ?? Common.BusinessCalendar.TodayInPakistan(),
            Subtotal = subtotal,
            TaxAmount = tax,
            GrandTotal = grand,
            FiscalStatus = fiscalStatus,
            LifecycleStatus = InvoiceLifecycleStatus.Finalized,
            CreatedByUserId = tenantContext.UserId,
            UpdatedByUserId = tenantContext.UserId,
            UpdatedAtUtc = DateTime.UtcNow,
            Lines = lines,
        };

        var created = await billings.CreateAsync(billing, ct);

        await BillingFiscalEnqueue.EnqueueIfNeededAsync(
            tenantId,
            created,
            patient.Province,
            command.SubmitToFbr,
            command.SubmitToProvincial,
            outbox,
            ct);

        return created;
    }
}