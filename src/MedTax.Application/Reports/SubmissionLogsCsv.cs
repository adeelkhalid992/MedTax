using System.Globalization;
using System.Text;
using MedTax.Application.Abstractions.Persistence;

namespace MedTax.Application.Reports;

public static class SubmissionLogsCsv
{
    public static string FormatFiscal(IReadOnlyList<FiscalSubmissionRow> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine("SubmittedAtUtc,InvoiceNumber,Success,Irn,ErrorMessage");
        foreach (var r in rows)
        {
            sb.Append(CsvFormatting.Escape(r.SubmittedAtUtc.ToString("o", CultureInfo.InvariantCulture)));
            sb.Append(',');
            sb.Append(CsvFormatting.Escape(r.InvoiceNumber));
            sb.Append(',');
            sb.Append(r.Success ? "true" : "false");
            sb.Append(',');
            sb.Append(CsvFormatting.Escape(r.Irn ?? ""));
            sb.Append(',');
            sb.Append(CsvFormatting.Escape(r.ErrorMessage ?? ""));
            sb.AppendLine();
        }

        return sb.ToString();
    }

    public static string FormatProvincial(IReadOnlyList<ProvincialSubmissionRow> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine("SubmittedAtUtc,InvoiceNumber,Rail,Success,ReferenceNo,ErrorMessage");
        foreach (var r in rows)
        {
            sb.Append(CsvFormatting.Escape(r.SubmittedAtUtc.ToString("o", CultureInfo.InvariantCulture)));
            sb.Append(',');
            sb.Append(CsvFormatting.Escape(r.InvoiceNumber));
            sb.Append(',');
            sb.Append(CsvFormatting.Escape(r.Rail));
            sb.Append(',');
            sb.Append(r.Success ? "true" : "false");
            sb.Append(',');
            sb.Append(CsvFormatting.Escape(r.ReferenceNo ?? ""));
            sb.Append(',');
            sb.Append(CsvFormatting.Escape(r.ErrorMessage ?? ""));
            sb.AppendLine();
        }

        return sb.ToString();
    }
}