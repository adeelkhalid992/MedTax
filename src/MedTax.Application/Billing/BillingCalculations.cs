using Pakistan.Fiscal.Core.Validation;

namespace MedTax.Application.Billing;

public static class BillingCalculations
{
  public static decimal ProvincialTaxRatePercent(string province) =>
        province.Equals("Punjab", StringComparison.OrdinalIgnoreCase) ? 16m : 0m;

  public static (decimal Subtotal, decimal Tax, decimal Grand) Compute(
      IReadOnlyList<BillingLineInput> lines,
      string patientProvince)
  {
    var taxRate = ProvincialTaxRatePercent(patientProvince);
    decimal subtotal = 0;
    decimal tax = 0;
    foreach (var line in lines)
    {
      var amount = FieldNormalizer.RoundInvoiceMoney(line.Rate * line.Quantity);
      var lineTax = taxRate > 0 && amount >= FieldLimits.MinConsultationPraPunjab
          ? FieldNormalizer.RoundInvoiceMoney(amount * taxRate / 100m)
          : 0m;
      subtotal += amount;
      tax += lineTax;
    }
    var grand = FieldNormalizer.RoundInvoiceMoney(subtotal + tax);
    return (subtotal, tax, grand);
  }

  public static bool RequiresFbrPosting(decimal grandTotal) => grandTotal >= FieldLimits.MinFeeForFbr;
}

public sealed record BillingLineInput(
    string Description,
    int Quantity,
    decimal Rate,
    string? HsCode,
    byte LineType);