using System.Globalization;
using System.Text;

namespace MedTax.Application.Reports;

public static class BillingLedgerCsv
{
    private static readonly string[] Headers =
    [
        "InvoiceDate",
        "InvoiceNumber",
        "OutletName",
        "PatientName",
        "MrNumber",
        "Subtotal",
        "TaxAmount",
        "GrandTotal",
        "FiscalStatus",
        "FbrIrn",
        "CreditNoteCount",
        "TotalCreditedGrandTotal",
        "CanIssueMoreCredit",
        "PraInvoiceStatus",
        "PraCreditStatus",
        "CreditNoteFiscalStatus",
    ];

    public static string Format(IReadOnlyList<BillingLedgerRow> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", Headers));
        foreach (var r in rows)
        {
            var dateText = r.InvoiceDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "";
            sb.Append(CsvFormatting.Escape(dateText));
            sb.Append(',');
            sb.Append(CsvFormatting.Escape(r.InvoiceNumber));
            sb.Append(',');
            sb.Append(CsvFormatting.Escape(r.OutletName));
            sb.Append(',');
            sb.Append(CsvFormatting.Escape(r.PatientName));
            sb.Append(',');
            sb.Append(CsvFormatting.Escape(r.MrNumber));
            sb.Append(',');
            sb.Append(r.Subtotal.ToString("F2", CultureInfo.InvariantCulture));
            sb.Append(',');
            sb.Append(r.TaxAmount.ToString("F2", CultureInfo.InvariantCulture));
            sb.Append(',');
            sb.Append(r.GrandTotal.ToString("F2", CultureInfo.InvariantCulture));
            sb.Append(',');
            sb.Append(CsvFormatting.Escape(FormatFiscalStatus(r.FiscalStatus)));
            sb.Append(',');
            sb.Append(CsvFormatting.Escape(r.FbrIrn ?? ""));
            sb.Append(',');
            sb.Append(r.CreditNoteCount.ToString(CultureInfo.InvariantCulture));
            sb.Append(',');
            sb.Append(r.TotalCreditedGrandTotal.ToString("F2", CultureInfo.InvariantCulture));
            sb.Append(',');
            sb.Append(r.CanIssueMoreCredit ? "true" : "false");
            sb.Append(',');
            sb.Append(CsvFormatting.Escape(FormatPraStatus(r.TaxAmount, r.InvoicePraFailed)));
            sb.Append(',');
            sb.Append(CsvFormatting.Escape(FormatPraCreditStatus(r.CreditNotePraApplicable, r.CreditNotePraFailed)));
            sb.Append(',');
            sb.Append(CsvFormatting.Escape(FormatCreditFiscalStatus(r.LatestCreditNoteFiscalStatus)));
            sb.AppendLine();
        }

        return sb.ToString();
    }

    private static string FormatCreditFiscalStatus(Domain.Entities.FiscalStatus? status) =>
        status is null ? "" : FormatFiscalStatus(status.Value);

    private static string FormatPraCreditStatus(bool applicable, bool? creditNotePraFailed)
    {
        if (!applicable)
            return "Not applicable";
        if (creditNotePraFailed is null)
            return "Pending";
        return creditNotePraFailed.Value ? "Failed" : "Posted";
    }

    private static string FormatPraStatus(decimal taxAmount, bool? invoicePraFailed)
    {
        if (taxAmount <= 0)
            return "Not applicable";
        if (invoicePraFailed is null)
            return "Pending";
        return invoicePraFailed.Value ? "Failed" : "Posted";
    }

    private static string FormatFiscalStatus(Domain.Entities.FiscalStatus status) => status switch
    {
        Domain.Entities.FiscalStatus.NotRequired => "Not required",
        Domain.Entities.FiscalStatus.Pending => "Pending",
        Domain.Entities.FiscalStatus.Posted => "Posted",
        Domain.Entities.FiscalStatus.Failed => "Failed",
        _ => status.ToString(),
    };
}