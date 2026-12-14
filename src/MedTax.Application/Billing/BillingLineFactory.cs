using MedTax.Domain.Entities;
using Pakistan.Fiscal.Core.Validation;

namespace MedTax.Application.Billing;

internal static class BillingLineFactory
{
    public static List<BillingLine> BuildLines(IReadOnlyList<BillingLineInput> inputs, string patientProvince)
    {
        var taxRate = BillingCalculations.ProvincialTaxRatePercent(patientProvince);
        var lines = new List<BillingLine>(inputs.Count);
        foreach (var input in inputs)
        {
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
                HsCode = input.HsCode ?? "998314",
                LineType = input.LineType,
            });
        }

        return lines;
    }
}