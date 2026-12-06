using MedTax.Domain.Entities;

namespace MedTax.Application.Billing;

public static class CreditNoteRemaining
{
    public static Dictionary<Guid, int> SumCreditedQuantities(IEnumerable<CreditNote> creditNotes)
    {
        var map = new Dictionary<Guid, int>();
        foreach (var note in creditNotes)
        {
            foreach (var line in note.Lines)
            {
                if (line.OriginalBillingLineId is not Guid billingLineId)
                    continue;
                map[billingLineId] = map.GetValueOrDefault(billingLineId) + line.Quantity;
            }
        }

        return map;
    }

    public static bool HasRemaining(BillingInvoice invoice, IReadOnlyDictionary<Guid, int> credited)
    {
        foreach (var line in invoice.Lines)
        {
            var remaining = line.Quantity - credited.GetValueOrDefault(line.Id);
            if (remaining > 0)
                return true;
        }

        return false;
    }
}