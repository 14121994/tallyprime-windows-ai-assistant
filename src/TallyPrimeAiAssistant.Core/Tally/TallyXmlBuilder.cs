using System.Globalization;
using System.Xml.Linq;
using TallyPrimeAiAssistant.Core.Models;

namespace TallyPrimeAiAssistant.Core.Tally;

public static class TallyXmlBuilder
{
    public static string BuildCompaniesRequest()
    {
        var collection = new XElement("COLLECTION",
            new XAttribute("NAME", "AI Assistant Companies"),
            new XAttribute("ISMODIFY", "No"),
            new XElement("TYPE", "Company"),
            new XElement("FETCH", "Name"));

        return BuildCollectionExportEnvelope("AI Assistant Companies", collection);
    }

    public static string BuildLedgersRequest(string companyName)
    {
        var collection = new XElement("COLLECTION",
            new XAttribute("NAME", "AI Assistant Ledgers"),
            new XAttribute("ISMODIFY", "No"),
            new XElement("TYPE", "Ledger"),
            new XElement("FETCH", "Name,Parent,ClosingBalance"));

        return BuildCollectionExportEnvelope("AI Assistant Ledgers", collection, companyName);
    }

    public static string BuildStockItemsRequest(string companyName)
    {
        var collection = new XElement("COLLECTION",
            new XAttribute("NAME", "AI Assistant Stock Items"),
            new XAttribute("ISMODIFY", "No"),
            new XElement("TYPE", "Stock Item"),
            new XElement("FETCH", "Name,Parent,BaseUnits,ClosingBalance,ClosingValue,ReorderLevel"));

        return BuildCollectionExportEnvelope("AI Assistant Stock Items", collection, companyName);
    }

    public static string BuildReportExportRequest(string reportName, string companyName)
    {
        var body = new XElement("BODY",
            new XElement("DESC",
                BuildStaticVariables(companyName)));

        var envelope = new XElement("ENVELOPE",
            new XElement("HEADER",
                new XElement("VERSION", "1"),
                new XElement("TALLYREQUEST", "Export Data"),
                new XElement("TYPE", "Data"),
                new XElement("ID", reportName)),
            body);

        return ToXml(envelope);
    }

    public static string BuildLedgerImportRequest(LedgerDraft ledger, string companyName)
    {
        var ledgerElement = new XElement("LEDGER",
            new XAttribute("NAME", ledger.Name),
            new XAttribute("RESERVEDNAME", string.Empty),
            new XAttribute("ACTION", "Create"),
            new XElement("NAME", ledger.Name),
            new XElement("PARENT", ledger.Parent),
            new XElement("COUNTRYNAME", ledger.CountryName),
            OptionalElement("MAILINGNAME", ledger.MailingName),
            OptionalElement("LEDSTATENAME", ledger.StateName),
            OptionalElement("GSTREGISTRATIONTYPE", ledger.GstRegistrationType),
            OptionalElement("PARTYGSTIN", ledger.Gstin),
            OptionalElement("OPENINGBALANCE", ledger.OpeningBalance));

        var envelope = BuildImportEnvelope("All Masters", companyName,
            new XElement("TALLYMESSAGE",
                new XAttribute(XNamespace.Xmlns + "UDF", "TallyUDF"),
                ledgerElement));

        return ToXml(envelope);
    }

    public static string BuildVoucherImportRequest(VoucherDraft voucher, string companyName)
    {
        var voucherElement = new XElement("VOUCHER",
            new XAttribute("VCHTYPE", voucher.VoucherType),
            new XAttribute("ACTION", "Create"),
            new XAttribute("OBJVIEW", "Accounting Voucher View"),
            new XElement("DATE", voucher.Date.ToString("yyyyMMdd", CultureInfo.InvariantCulture)),
            OptionalElement("VOUCHERNUMBER", voucher.VoucherNumber),
            new XElement("VOUCHERTYPENAME", voucher.VoucherType),
            OptionalElement("PARTYLEDGERNAME", voucher.PartyLedgerName),
            OptionalElement("NARRATION", voucher.Narration),
            voucher.LedgerLines.Select(BuildLedgerLine));

        var envelope = BuildImportEnvelope("Vouchers", companyName,
            new XElement("TALLYMESSAGE",
                new XAttribute(XNamespace.Xmlns + "UDF", "TallyUDF"),
                voucherElement));

        return ToXml(envelope);
    }

    private static XElement BuildLedgerLine(VoucherLedgerLine line)
    {
        var signedAmount = line.IsDebit ? -Math.Abs(line.Amount) : Math.Abs(line.Amount);

        return new XElement("ALLLEDGERENTRIES.LIST",
            new XElement("LEDGERNAME", line.LedgerName),
            new XElement("ISDEEMEDPOSITIVE", line.IsDebit ? "Yes" : "No"),
            new XElement("AMOUNT", signedAmount.ToString("0.00", CultureInfo.InvariantCulture)),
            string.IsNullOrWhiteSpace(line.BillReference)
                ? null
                : new XElement("BILLALLOCATIONS.LIST",
                    new XElement("NAME", line.BillReference),
                    new XElement("BILLTYPE", "New Ref"),
                    new XElement("AMOUNT", signedAmount.ToString("0.00", CultureInfo.InvariantCulture))));
    }

    private static string BuildCollectionExportEnvelope(string collectionName, XElement collection, string companyName = "")
    {
        var envelope = new XElement("ENVELOPE",
            new XElement("HEADER",
                new XElement("VERSION", "1"),
                new XElement("TALLYREQUEST", "Export"),
                new XElement("TYPE", "Collection"),
                new XElement("ID", collectionName)),
            new XElement("BODY",
                new XElement("DESC",
                    BuildStaticVariables(companyName),
                    new XElement("TDL",
                        new XElement("TDLMESSAGE", collection)))));

        return ToXml(envelope);
    }

    private static XElement BuildImportEnvelope(string reportName, string companyName, XElement tallyMessage)
    {
        return new XElement("ENVELOPE",
            new XElement("HEADER",
                new XElement("TALLYREQUEST", "Import Data")),
            new XElement("BODY",
                new XElement("IMPORTDATA",
                    new XElement("REQUESTDESC",
                        new XElement("REPORTNAME", reportName),
                        BuildStaticVariables(companyName)),
                    new XElement("REQUESTDATA", tallyMessage))));
    }

    private static XElement BuildStaticVariables(string companyName)
    {
        var variables = new XElement("STATICVARIABLES",
            new XElement("SVEXPORTFORMAT", "$$SysName:XML"));

        if (!string.IsNullOrWhiteSpace(companyName))
        {
            variables.Add(new XElement("SVCURRENTCOMPANY", companyName));
        }

        return variables;
    }

    private static XElement? OptionalElement(string name, string value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : new XElement(name, value);
    }

    private static string ToXml(XElement envelope)
    {
        return new XDocument(envelope).ToString(SaveOptions.DisableFormatting);
    }
}
