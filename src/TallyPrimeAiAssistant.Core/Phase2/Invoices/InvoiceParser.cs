using System.Globalization;
using System.Text.RegularExpressions;

namespace TallyPrimeAiAssistant.Core.Phase2.Invoices;

public sealed partial class InvoiceParser
{
    public InvoiceOcrResult Parse(OcrExtractionResult extraction)
    {
        var result = new InvoiceOcrResult
        {
            SourcePath = extraction.SourcePath,
            RawText = extraction.RawText,
            MeanOcrConfidence = extraction.MeanConfidence
        };

        var text = Normalize(extraction.RawText);
        result.PartyGstin = FirstMatch(text, GstinRegex());
        result.InvoiceNumber = ExtractInvoiceNumber(text);
        result.InvoiceDate = ExtractDate(text);
        result.PartyName = ExtractPartyName(text);
        result.CgstAmount = ExtractAmount(text, CgstRegex());
        result.SgstAmount = ExtractAmount(text, SgstRegex());
        result.IgstAmount = ExtractAmount(text, IgstRegex());
        result.TotalAmount = ExtractTotal(text);
        result.TaxableAmount = ExtractTaxable(text, result);

        foreach (var item in ExtractItems(text, result.TaxAmount))
        {
            result.Items.Add(item);
        }

        result.ParseConfidence = CalculateParseConfidence(result, extraction.MeanConfidence);
        FillReviewFields(result);
        return result;
    }

    private static string ExtractInvoiceNumber(string text)
    {
        foreach (var regex in new[] { InvoiceNoRegex(), InvoiceNumberRegex(), BillNoRegex() })
        {
            var match = regex.Match(text);
            if (match.Success)
            {
                return CleanToken(match.Groups["value"].Value);
            }
        }

        return string.Empty;
    }

    private static DateOnly? ExtractDate(string text)
    {
        foreach (var match in DateRegex().Matches(text).Cast<Match>())
        {
            var value = match.Groups["value"].Value;
            foreach (var format in new[] { "dd/MM/yyyy", "d/M/yyyy", "dd-MM-yyyy", "d-M-yyyy", "yyyy-MM-dd", "dd.MM.yyyy", "d.MM.yyyy" })
            {
                if (DateOnly.TryParseExact(value, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                {
                    return date;
                }
            }

            if (DateOnly.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            {
                return parsed;
            }
        }

        return null;
    }

    private static string ExtractPartyName(string text)
    {
        foreach (var regex in new[] { SupplierRegex(), CustomerRegex(), PartyRegex() })
        {
            var match = regex.Match(text);
            if (match.Success)
            {
                return CleanParty(match.Groups["value"].Value);
            }
        }

        var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return lines.FirstOrDefault(line => line.Length is > 4 and < 80 && !line.Contains("invoice", StringComparison.OrdinalIgnoreCase)) ?? string.Empty;
    }

    private static decimal ExtractTotal(string text)
    {
        var matches = TotalRegex().Matches(text);
        for (var index = matches.Count - 1; index >= 0; index--)
        {
            if (TryAmount(matches[index].Groups["value"].Value, out var amount))
            {
                return amount;
            }
        }

        var amounts = AnyAmountRegex().Matches(text)
            .Select(match => TryAmount(match.Groups["value"].Value, out var amount) ? amount : 0)
            .Where(amount => amount > 0)
            .OrderDescending()
            .ToList();

        return amounts.FirstOrDefault();
    }

    private static decimal ExtractTaxable(string text, InvoiceOcrResult result)
    {
        var taxable = ExtractAmount(text, TaxableRegex());
        if (taxable > 0)
        {
            return taxable;
        }

        if (result.TotalAmount > result.TaxAmount)
        {
            return result.TotalAmount - result.TaxAmount;
        }

        return result.Items.Sum(item => item.TaxableAmount);
    }

    private static decimal ExtractAmount(string text, Regex regex)
    {
        var matches = regex.Matches(text);
        for (var index = matches.Count - 1; index >= 0; index--)
        {
            if (TryAmount(matches[index].Groups["value"].Value, out var amount))
            {
                return amount;
            }
        }

        return 0;
    }

    private static IReadOnlyList<InvoiceLineItem> ExtractItems(string text, decimal invoiceTax)
    {
        var items = new List<InvoiceLineItem>();
        foreach (var line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (line.Length < 12 || !char.IsLetter(line[0]))
            {
                continue;
            }

            var match = ItemLineRegex().Match(line);
            if (!match.Success)
            {
                continue;
            }

            if (!TryAmount(match.Groups["amount"].Value, out var amount) || amount <= 0)
            {
                continue;
            }

            var description = CleanParty(match.Groups["desc"].Value);
            if (description.Contains("total", StringComparison.OrdinalIgnoreCase)
                || description.Contains("tax", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var item = new InvoiceLineItem
            {
                Description = description,
                HsnOrSac = match.Groups["hsn"].Value,
                TaxableAmount = amount,
                TotalAmount = amount,
                Confidence = 0.55m
            };

            if (decimal.TryParse(match.Groups["qty"].Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var quantity))
            {
                item.Quantity = quantity;
            }

            if (decimal.TryParse(match.Groups["rate"].Value.Replace(",", string.Empty), NumberStyles.Number, CultureInfo.InvariantCulture, out var rate))
            {
                item.Rate = rate;
            }

            items.Add(item);
        }

        if (items.Count == 0)
        {
            return items;
        }

        var taxableTotal = items.Sum(item => item.TaxableAmount);
        if (taxableTotal > 0 && invoiceTax > 0)
        {
            foreach (var item in items)
            {
                item.TaxAmount = Math.Round(invoiceTax * (item.TaxableAmount / taxableTotal), 2);
                item.TotalAmount = item.TaxableAmount + item.TaxAmount;
            }
        }

        return items;
    }

    private static void FillReviewFields(InvoiceOcrResult result)
    {
        result.Fields.Clear();
        AddField(result, "Party", result.PartyName, result.PartyName.Length > 0 ? 0.75m : 0.15m);
        AddField(result, "GSTIN", result.PartyGstin, result.PartyGstin.Length > 0 ? 0.85m : 0.20m);
        AddField(result, "Invoice No", result.InvoiceNumber, result.InvoiceNumber.Length > 0 ? 0.80m : 0.15m);
        AddField(result, "Invoice Date", result.InvoiceDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty, result.InvoiceDate.HasValue ? 0.80m : 0.15m);
        AddField(result, "Taxable", result.TaxableAmount.ToString("0.00", CultureInfo.InvariantCulture), result.TaxableAmount > 0 ? 0.70m : 0.20m);
        AddField(result, "CGST", result.CgstAmount.ToString("0.00", CultureInfo.InvariantCulture), 0.70m);
        AddField(result, "SGST", result.SgstAmount.ToString("0.00", CultureInfo.InvariantCulture), 0.70m);
        AddField(result, "IGST", result.IgstAmount.ToString("0.00", CultureInfo.InvariantCulture), 0.70m);
        AddField(result, "Total", result.TotalAmount.ToString("0.00", CultureInfo.InvariantCulture), result.TotalAmount > 0 ? 0.75m : 0.20m);
    }

    private static void AddField(InvoiceOcrResult result, string field, string value, decimal fieldConfidence)
    {
        var combined = Math.Min(1, Math.Max(0, (result.MeanOcrConfidence + fieldConfidence) / 2m));
        result.Fields.Add(new ExtractionFieldReview
        {
            Field = field,
            Value = value,
            Confidence = combined,
            NeedsReview = combined < 0.70m || string.IsNullOrWhiteSpace(value)
        });
    }

    private static decimal CalculateParseConfidence(InvoiceOcrResult result, decimal ocrConfidence)
    {
        var score = 0m;
        var total = 6m;

        if (!string.IsNullOrWhiteSpace(result.PartyName)) score++;
        if (!string.IsNullOrWhiteSpace(result.PartyGstin)) score++;
        if (!string.IsNullOrWhiteSpace(result.InvoiceNumber)) score++;
        if (result.InvoiceDate.HasValue) score++;
        if (result.TotalAmount > 0) score++;
        if (result.TaxableAmount > 0 || result.Items.Count > 0) score++;

        return Math.Round(((score / total) * 0.70m) + (ocrConfidence * 0.30m), 2);
    }

    private static string Normalize(string text)
    {
        return text.Replace("\r\n", "\n").Replace('\r', '\n');
    }

    private static string FirstMatch(string text, Regex regex)
    {
        var match = regex.Match(text);
        return match.Success ? match.Value.ToUpperInvariant() : string.Empty;
    }

    private static bool TryAmount(string value, out decimal amount)
    {
        var clean = value.Replace(",", string.Empty).Trim();
        return decimal.TryParse(clean, NumberStyles.Number, CultureInfo.InvariantCulture, out amount);
    }

    private static string CleanToken(string value)
    {
        return value.Trim().Trim(':', '#', '-', '.', ',', ';');
    }

    private static string CleanParty(string value)
    {
        var clean = value.Trim().Trim(':', '-', '.', ',', ';');
        return Regex.Replace(clean, @"\s+", " ");
    }

    [GeneratedRegex(@"\b[0-9]{2}[A-Z]{5}[0-9]{4}[A-Z][1-9A-Z]Z[0-9A-Z]\b", RegexOptions.IgnoreCase)]
    private static partial Regex GstinRegex();

    [GeneratedRegex(@"invoice\s*(?:no|number|#)\s*[:#\-]?\s*(?<value>[A-Z0-9\/\-]+)", RegexOptions.IgnoreCase)]
    private static partial Regex InvoiceNoRegex();

    [GeneratedRegex(@"inv\s*(?:no|#)\s*[:#\-]?\s*(?<value>[A-Z0-9\/\-]+)", RegexOptions.IgnoreCase)]
    private static partial Regex InvoiceNumberRegex();

    [GeneratedRegex(@"bill\s*(?:no|number|#)\s*[:#\-]?\s*(?<value>[A-Z0-9\/\-]+)", RegexOptions.IgnoreCase)]
    private static partial Regex BillNoRegex();

    [GeneratedRegex(@"(?:date|dated)\s*[:\-]?\s*(?<value>\d{1,2}[\/\-.]\d{1,2}[\/\-.]\d{2,4}|\d{4}-\d{1,2}-\d{1,2})", RegexOptions.IgnoreCase)]
    private static partial Regex DateRegex();

    [GeneratedRegex(@"(?:supplier|seller|bill\s*from|from)\s*[:\-]\s*(?<value>[A-Za-z0-9 &().,\-]{3,80})", RegexOptions.IgnoreCase)]
    private static partial Regex SupplierRegex();

    [GeneratedRegex(@"(?:customer|buyer|bill\s*to|ship\s*to|to)\s*[:\-]\s*(?<value>[A-Za-z0-9 &().,\-]{3,80})", RegexOptions.IgnoreCase)]
    private static partial Regex CustomerRegex();

    [GeneratedRegex(@"(?:party)\s*[:\-]\s*(?<value>[A-Za-z0-9 &().,\-]{3,80})", RegexOptions.IgnoreCase)]
    private static partial Regex PartyRegex();

    [GeneratedRegex(@"(?:cgst)\s*[:\-]?\s*(?<value>\d[\d,]*(?:\.\d+)?)", RegexOptions.IgnoreCase)]
    private static partial Regex CgstRegex();

    [GeneratedRegex(@"(?:sgst)\s*[:\-]?\s*(?<value>\d[\d,]*(?:\.\d+)?)", RegexOptions.IgnoreCase)]
    private static partial Regex SgstRegex();

    [GeneratedRegex(@"(?:igst)\s*[:\-]?\s*(?<value>\d[\d,]*(?:\.\d+)?)", RegexOptions.IgnoreCase)]
    private static partial Regex IgstRegex();

    [GeneratedRegex(@"(?:taxable\s*(?:value|amount)|sub\s*total|subtotal)\s*[:\-]?\s*(?<value>\d[\d,]*(?:\.\d+)?)", RegexOptions.IgnoreCase)]
    private static partial Regex TaxableRegex();

    [GeneratedRegex(@"(?:grand\s*total|invoice\s*total|total\s*amount|amount\s*payable|net\s*amount|total)\s*[:\-]?\s*(?<value>\d[\d,]*(?:\.\d+)?)", RegexOptions.IgnoreCase)]
    private static partial Regex TotalRegex();

    [GeneratedRegex(@"(?<value>\d[\d,]*(?:\.\d+)?)")]
    private static partial Regex AnyAmountRegex();

    [GeneratedRegex(@"^(?<desc>[A-Za-z][A-Za-z0-9 &().,\-/]{3,80})\s+(?<hsn>\d{4,8})?\s*(?<qty>\d+(?:\.\d+)?)?\s*(?<rate>\d[\d,]*(?:\.\d+)?)?\s+(?<amount>\d[\d,]*(?:\.\d+)?)$", RegexOptions.IgnoreCase)]
    private static partial Regex ItemLineRegex();
}
