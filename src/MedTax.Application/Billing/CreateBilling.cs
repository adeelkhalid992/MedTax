using System.Text.Json;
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
        var taxRate = BillingCalculations.ProvincialTaxRatePercent(patient.Province);

        var lines = new List<BillingLine>();
        for (var i = 0; i < inputs.Count; i++)
        {
            var input = inputs[i];
            var amount = FieldNormalizer.RoundInvoiceMoney(input.Rate * input.Quantity);
            var lineTax = taxRate > 0 && amount >= FieldLimits.MinConsultationPraPunjab
                ? FieldNormalizer.RoundInvoiceMoney(amount * taxRate / 100m)
                : 0m;
            lines.Add(new BillingLine
            {
                Id = Guid.NewGuid(),
                Description = input.Description,
                Quantity = input.Quantity,
                Rate = input.Rate,
                Amount = amount,
                TaxRatePercent = lineTax > 0 ? taxRate : 0,
                TaxAmount = lineTax,
                HsCode = input.HsCode ?? "998314", // default services HS placeholder — replace per catalog
                LineType = input.LineType,
            });
        }

        var fiscalStatus = BillingCalculations.RequiresFbrPosting(grand)
            ? (command.SubmitToFbr ? FiscalStatus.Pending : FiscalStatus.Pending)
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
            Lines = lines,
        };

        var created = await billings.CreateAsync(billing, ct);

        if (command.SubmitToFbr && fiscalStatus == FiscalStatus.Pending)
        {
            var payload = JsonSerializer.Serialize(new { BillingId = created.Id, TenantId = tenantId });
            await outbox.EnqueueAsync(tenantId, "FiscalPost", payload, ct);
        }

        if (command.SubmitToProvincial && tax > 0
            && patient.Province.Equals("Punjab", StringComparison.OrdinalIgnoreCase))
        {
            var payload = JsonSerializer.Serialize(new { BillingId = created.Id, TenantId = tenantId });
            await outbox.EnqueueAsync(tenantId, "ProvincialPost", payload, ct);
        }

        return created;
    }
}