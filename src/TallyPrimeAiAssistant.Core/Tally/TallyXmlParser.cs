using System.Xml.Linq;
using System.Globalization;
using TallyPrimeAiAssistant.Core.Models;
using TallyPrimeAiAssistant.Core.Phase2.Banking;
using TallyPrimeAiAssistant.Core.Phase2.Inventory;

namespace TallyPrimeAiAssistant.Core.Tally;

public static class TallyXmlParser
{
    public static IReadOnlyList<CompanyInfo> ParseCompanies(string xml)
    {
        var document = SafeParse(xml);
        if (document is null)
        {
            return Array.Empty<CompanyInfo>();
        }

        var names = document.Descendants()
            .Where(element => element.Name.LocalName.Equals("COMPANY", StringComparison.OrdinalIgnoreCase))
            .Select(element => AttributeOrChild(element, "NAME"))
            .Concat(document.Descendants()
                .Where(element => element.Name.LocalName.Equals("NAME", StringComparison.OrdinalIgnoreCase)
                                  && element.Parent?.Name.LocalName.Equals("COMPANY", StringComparison.OrdinalIgnoreCase) == true)
                .Select(element => element.Value))
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(value => value, StringComparer.OrdinalIgnoreCase)
            .Select(value => new CompanyInfo { Name = value })
            .ToList();

        return names;
    }

    public static IReadOnlyList<LedgerInfo> ParseLedgers(string xml)
    {
        var document = SafeParse(xml);
        if (document is null)
        {
            return Array.Empty<LedgerInfo>();
        }

        return document.Descendants()
            .Where(element => element.Name.LocalName.Equals("LEDGER", StringComparison.OrdinalIgnoreCase))
            .Select(element => new LedgerInfo
            {
                Name = AttributeOrChild(element, "NAME"),
                Parent = ChildValue(element, "PARENT"),
                ClosingBalance = ChildValue(element, "CLOSINGBALANCE")
            })
            .Where(ledger => !string.IsNullOrWhiteSpace(ledger.Name))
            .DistinctBy(ledger => ledger.Name, StringComparer.OrdinalIgnoreCase)
            .OrderBy(ledger => ledger.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static IReadOnlyList<StockItemInfo> ParseStockItems(string xml)
    {
        var document = SafeParse(xml);
        if (document is null)
        {
            return Array.Empty<StockItemInfo>();
        }

        return document.Descendants()
            .Where(element => element.Name.LocalName.Equals("STOCKITEM", StringComparison.OrdinalIgnoreCase))
            .Select(element => new StockItemInfo
            {
                Name = AttributeOrChild(element, "NAME"),
                Group = ChildValue(element, "PARENT"),
                BaseUnits = ChildValue(element, "BASEUNITS"),
                ClosingQuantity = DecimalFromTallyValue(ChildValue(element, "CLOSINGBALANCE")),
                ClosingValue = DecimalFromTallyValue(ChildValue(element, "CLOSINGVALUE")),
                ReorderLevel = DecimalFromTallyValue(ChildValue(element, "REORDERLEVEL"))
            })
            .Where(item => !string.IsNullOrWhiteSpace(item.Name))
            .DistinctBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
            .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static TallyImportResult ParseImportResult(string xml)
    {
        var document = SafeParse(xml);
        if (document is null)
        {
            return new TallyImportResult
            {
                RawResponse = xml,
                Errors = 1,
                LineError = "Tally returned a response that was not valid XML."
            };
        }

        return new TallyImportResult
        {
            Created = IntValue(document, "CREATED"),
            Altered = IntValue(document, "ALTERED"),
            Deleted = IntValue(document, "DELETED"),
            Errors = IntValue(document, "ERRORS"),
            LineError = FirstValue(document, "LINEERROR"),
            RawResponse = xml
        };
    }

    public static IReadOnlyList<BankVoucherSummary> ParseVoucherSummaries(string xml)
    {
        var document = SafeParse(xml);
        if (document is null)
        {
            return Array.Empty<BankVoucherSummary>();
        }

        return document.Descendants()
            .Where(element => element.Name.LocalName.Equals("VOUCHER", StringComparison.OrdinalIgnoreCase))
            .Select(element => new BankVoucherSummary
            {
                Date = DateFromTallyValue(ChildValue(element, "DATE")),
                VoucherType = ChildValue(element, "VOUCHERTYPENAME"),
                VoucherNumber = ChildValue(element, "VOUCHERNUMBER"),
                PartyLedgerName = ChildValue(element, "PARTYLEDGERNAME"),
                Amount = VoucherAmount(element)
            })
            .Where(voucher => voucher.Amount > 0)
            .ToList();
    }

    public static string GetShortText(string xml, int maxCharacters)
    {
        if (string.IsNullOrWhiteSpace(xml))
        {
            return string.Empty;
        }

        var compact = xml.Replace("\r", string.Empty).Replace("\n", " ");
        return compact.Length <= maxCharacters
            ? compact
            : compact[..maxCharacters] + "...";
    }

    private static XDocument? SafeParse(string xml)
    {
        if (string.IsNullOrWhiteSpace(xml))
        {
            return null;
        }

        try
        {
            return XDocument.Parse(xml);
        }
        catch
        {
            return null;
        }
    }

    private static string AttributeOrChild(XElement element, string name)
    {
        return element.Attributes()
                   .FirstOrDefault(attribute => attribute.Name.LocalName.Equals(name, StringComparison.OrdinalIgnoreCase))
                   ?.Value
               ?? ChildValue(element, name);
    }

    private static string ChildValue(XElement element, string name)
    {
        return element.Elements()
                   .FirstOrDefault(child => child.Name.LocalName.Equals(name, StringComparison.OrdinalIgnoreCase))
                   ?.Value.Trim()
               ?? string.Empty;
    }

    private static string FirstValue(XDocument document, string name)
    {
        return document.Descendants()
                   .FirstOrDefault(element => element.Name.LocalName.Equals(name, StringComparison.OrdinalIgnoreCase))
                   ?.Value.Trim()
               ?? string.Empty;
    }

    private static int IntValue(XDocument document, string name)
    {
        return int.TryParse(FirstValue(document, name), out var value) ? value : 0;
    }

    private static decimal DecimalFromTallyValue(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return 0;
        }

        var numeric = new string(value.Trim()
            .TakeWhile(character => char.IsDigit(character) || character is '-' or '+' or '.' or ',')
            .ToArray())
            .Replace(",", string.Empty);

        return decimal.TryParse(numeric, NumberStyles.Number, CultureInfo.InvariantCulture, out var result) ? result : 0;
    }

    private static DateOnly DateFromTallyValue(string value)
    {
        return DateOnly.TryParseExact(value.Trim(), "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : DateOnly.FromDateTime(DateTime.Today);
    }

    private static decimal VoucherAmount(XElement voucher)
    {
        return voucher.Descendants()
            .Where(element => element.Name.LocalName.Equals("AMOUNT", StringComparison.OrdinalIgnoreCase))
            .Select(element => Math.Abs(DecimalFromTallyValue(element.Value)))
            .DefaultIfEmpty(0)
            .Max();
    }
}
