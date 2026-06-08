using System.Globalization;
using System.Text.RegularExpressions;

namespace TallyPrimeAiAssistant.Core.Phase2.Invoices;

public sealed partial class GstValidationService
{
    public IReadOnlyList<GstCheckMessage> Validate(InvoiceOcrResult invoice)
    {
        var checks = new List<GstCheckMessage>();

        if (string.IsNullOrWhiteSpace(invoice.PartyGstin))
        {
            checks.Add(Warning("GSTIN was not detected."));
        }
        else if (!GstinRegex().IsMatch(invoice.PartyGstin))
        {
            checks.Add(Error("GSTIN format is invalid."));
        }
        else
        {
            checks.Add(Info("GSTIN format looks valid."));
        }

        if (string.IsNullOrWhiteSpace(invoice.InvoiceNumber))
        {
            checks.Add(Error("Invoice number is missing."));
        }

        if (!invoice.InvoiceDate.HasValue)
        {
            checks.Add(Warning("Invoice date is missing or could not be parsed."));
        }

        if (invoice.CgstAmount > 0 && invoice.SgstAmount > 0 && Math.Abs(invoice.CgstAmount - invoice.SgstAmount) > 1)
        {
            checks.Add(Warning("CGST and SGST amounts are not equal."));
        }

        if (invoice.IgstAmount > 0 && (invoice.CgstAmount > 0 || invoice.SgstAmount > 0))
        {
            checks.Add(Warning("Both IGST and CGST/SGST were detected. Review place-of-supply and tax breakup."));
        }

        if (invoice.TotalAmount > 0 && invoice.TaxableAmount > 0)
        {
            var calculatedTotal = invoice.TaxableAmount + invoice.TaxAmount;
            if (Math.Abs(calculatedTotal - invoice.TotalAmount) > 1)
            {
                checks.Add(Warning($"Taxable + GST equals {calculatedTotal.ToString("0.00", CultureInfo.InvariantCulture)}, which differs from total {invoice.TotalAmount.ToString("0.00", CultureInfo.InvariantCulture)}."));
            }
            else
            {
                checks.Add(Info("GST breakup reconciles with invoice total."));
            }
        }

        foreach (var item in invoice.Items.Where(item => string.IsNullOrWhiteSpace(item.HsnOrSac)))
        {
            checks.Add(Warning($"HSN/SAC not detected for item \"{item.Description}\"."));
        }

        return checks;
    }

    private static GstCheckMessage Info(string message) => new() { Severity = GstCheckSeverity.Info, Message = message };
    private static GstCheckMessage Warning(string message) => new() { Severity = GstCheckSeverity.Warning, Message = message };
    private static GstCheckMessage Error(string message) => new() { Severity = GstCheckSeverity.Error, Message = message };

    [GeneratedRegex(@"\b[0-9]{2}[A-Z]{5}[0-9]{4}[A-Z][1-9A-Z]Z[0-9A-Z]\b", RegexOptions.IgnoreCase)]
    private static partial Regex GstinRegex();
}
