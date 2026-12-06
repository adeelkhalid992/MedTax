using MedTax.Domain.Entities;
using Pakistan.Fiscal.Core.Validation;

namespace MedTax.Application.Billing;

public sealed record CreditNoteLineSelection(Guid BillingLineId, int Quantity);

public static class CreditNoteLines
{
    public static (List<BillingLine> Lines, decimal Subtotal, decimal TaxAmount, decimal GrandTotal) Build(
        BillingInvoice original,
        IReadOnlyList<CreditNoteLineSelection>? selections,
        IReadOnlyDictionary<Guid, int> alreadyCreditedByLine)
    {
        if (selections is null or { Count: 0 })
            return BuildRemaining(original, alreadyCreditedByLine);

        var byId = original.Lines.ToDictionary(l => l.Id);
        var seen = new HashSet<Guid>();
        var creditLines = new List<BillingLine>(selections.Count);

        foreach (var sel in selections)
        {
            if (!seen.Add(sel.BillingLineId))
                throw new InvalidOperationException("credit_line_duplicate");

            if (!byId.TryGetValue(sel.BillingLineId, out var orig))
                throw new InvalidOperationException("credit_line_not_found");

            var remaining = orig.Quantity - alreadyCreditedByLine.GetValueOrDefault(orig.Id);
            if (sel.Quantity <= 0 || sel.Quantity > remaining)
                throw new InvalidOperationException("credit_line_quantity_invalid");

            creditLines.Add(CreateCreditLine(orig, sel.Quantity));
        }

        if (creditLines.Count == 0)
            throw new InvalidOperationException("credit_lines_required");

        var subtotal = creditLines.Sum(l => l.Amount);
        var taxAmount = creditLines.Sum(l => l.TaxAmount);
        return (creditLines, subtotal, taxAmount, subtotal + taxAmount);
    }

    private static (List<BillingLine> Lines, decimal Subtotal, decimal TaxAmount, decimal GrandTotal) BuildRemaining(
        BillingInvoice original,
        IReadOnlyDictionary<Guid, int> alreadyCreditedByLine)
    {
        var creditLines = new List<BillingLine>();
        foreach (var orig in original.Lines)
        {
            var remaining = orig.Quantity - alreadyCreditedByLine.GetValueOrDefault(orig.Id);
            if (remaining <= 0)
                continue;
            creditLines.Add(CreateCreditLine(orig, remaining));
        }

        if (creditLines.Count == 0)
            throw new InvalidOperationException("credit_nothing_remaining");

        var subtotal = creditLines.Sum(l => l.Amount);
        var taxAmount = creditLines.Sum(l => l.TaxAmount);
        return (creditLines, subtotal, taxAmount, subtotal + taxAmount);
    }

    private static BillingLine CreateCreditLine(BillingLine orig, int quantity)
    {
        var amount = FieldNormalizer.RoundInvoiceMoney(orig.Rate * quantity);
        var tax = orig.TaxRatePercent > 0
            ? FieldNormalizer.RoundInvoiceMoney(amount * orig.TaxRatePercent / 100m)
            : 0m;

        return new BillingLine
        {
            Id = Guid.NewGuid(),
            OriginalBillingLineId = orig.Id,
            Description = orig.Description,
            Quantity = quantity,
            Rate = orig.Rate,
            Amount = amount,
            TaxRatePercent = tax > 0 ? orig.TaxRatePercent : 0,
            TaxAmount = tax,
            HsCode = orig.HsCode,
            LineType = orig.LineType,
        };
    }
}