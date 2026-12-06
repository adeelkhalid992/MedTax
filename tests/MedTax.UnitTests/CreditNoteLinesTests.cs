using MedTax.Application.Billing;
using MedTax.Domain.Entities;

namespace MedTax.UnitTests;

public sealed class CreditNoteLinesTests
{
    [Fact]
    public void Build_partial_line_qty_recomputes_totals()
    {
        var lineId = Guid.NewGuid();
        var original = new BillingInvoice
        {
            Id = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            OutletId = Guid.NewGuid(),
            PatientId = Guid.NewGuid(),
            Subtotal = 2000m,
            TaxAmount = 0m,
            GrandTotal = 2000m,
            Lines =
            [
                new BillingLine
                {
                    Id = lineId,
                    Description = "Consultation",
                    Quantity = 2,
                    Rate = 1000m,
                    Amount = 2000m,
                    TaxRatePercent = 0,
                    TaxAmount = 0,
                    HsCode = "998314",
                },
            ],
        };

        var (lines, sub, tax, grand) = CreditNoteLines.Build(
            original,
            [new CreditNoteLineSelection(lineId, 1)],
            new Dictionary<Guid, int>());

        Assert.Single(lines);
        Assert.Equal(1, lines[0].Quantity);
        Assert.Equal(1000m, lines[0].Amount);
        Assert.Equal(1000m, sub);
        Assert.Equal(0m, tax);
        Assert.Equal(1000m, grand);
    }
}