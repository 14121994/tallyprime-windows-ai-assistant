using System.Globalization;
using System.Text;

namespace TallyPrimeAiAssistant.Core.Phase2.Banking;

public sealed class BankStatementParser
{
    public async Task<IReadOnlyList<BankStatementEntry>> ParseCsvAsync(string path, CancellationToken cancellationToken = default)
    {
        var lines = await File.ReadAllLinesAsync(path, cancellationToken);
        if (lines.Length == 0)
        {
            return [];
        }

        var headers = SplitCsvLine(lines[0]).Select(NormalizeHeader).ToList();
        var entries = new List<BankStatementEntry>();

        foreach (var line in lines.Skip(1).Where(value => !string.IsNullOrWhiteSpace(value)))
        {
            var values = SplitCsvLine(line);
            var row = headers.Select((header, index) => new { header, value = index < values.Count ? values[index] : string.Empty })
                .ToDictionary(item => item.header, item => item.value, StringComparer.OrdinalIgnoreCase);

            var debit = ParseAmount(First(row, "debit", "withdrawal", "withdrawals", "dr"));
            var credit = ParseAmount(First(row, "credit", "deposit", "deposits", "cr"));
            if (debit == 0 && credit == 0)
            {
                (debit, credit) = ParseSignedAmount(First(row, "amount", "transactionamount"));
            }

            entries.Add(new BankStatementEntry
            {
                Date = ParseDate(First(row, "date", "transactiondate", "valuedate")),
                Description = First(row, "description", "narration", "particulars", "remarks"),
                Reference = First(row, "reference", "ref", "chequeno", "utr"),
                Debit = debit,
                Credit = credit,
                Balance = ParseAmount(First(row, "balance", "closingbalance"))
            });
        }

        return entries.Where(entry => entry.Amount > 0).ToList();
    }

    private static string First(IReadOnlyDictionary<string, string> row, params string[] keys)
    {
        foreach (var key in keys)
        {
            if (row.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value))
            {
                return value.Trim();
            }
        }

        return string.Empty;
    }

    private static DateOnly ParseDate(string value)
    {
        foreach (var format in new[] { "dd/MM/yyyy", "d/M/yyyy", "dd-MM-yyyy", "d-M-yyyy", "yyyy-MM-dd", "dd.MM.yyyy", "d.MM.yyyy" })
        {
            if (DateOnly.TryParseExact(value.Trim(), format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                return date;
            }
        }

        return DateOnly.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            ? parsed
            : DateOnly.FromDateTime(DateTime.Today);
    }

    private static decimal ParseAmount(string value)
    {
        var clean = value.Replace(",", string.Empty)
            .Replace("INR", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("Rs.", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Trim();

        if (clean.EndsWith("DR", StringComparison.OrdinalIgnoreCase) || clean.EndsWith("CR", StringComparison.OrdinalIgnoreCase))
        {
            clean = clean[..^2].Trim();
        }

        return decimal.TryParse(clean, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount)
            ? Math.Abs(amount)
            : 0;
    }

    private static (decimal Debit, decimal Credit) ParseSignedAmount(string value)
    {
        var raw = value.Trim();
        var amount = ParseAmount(raw);
        if (amount == 0)
        {
            return (0, 0);
        }

        if (raw.Contains("DR", StringComparison.OrdinalIgnoreCase) || raw.StartsWith('-', StringComparison.Ordinal))
        {
            return (amount, 0);
        }

        return (0, amount);
    }

    private static string NormalizeHeader(string value)
    {
        var builder = new StringBuilder();
        foreach (var character in value)
        {
            if (char.IsLetterOrDigit(character))
            {
                builder.Append(char.ToLowerInvariant(character));
            }
        }

        return builder.ToString();
    }

    private static List<string> SplitCsvLine(string line)
    {
        var values = new List<string>();
        var builder = new StringBuilder();
        var quoted = false;

        for (var index = 0; index < line.Length; index++)
        {
            var character = line[index];
            if (character == '"')
            {
                if (quoted && index + 1 < line.Length && line[index + 1] == '"')
                {
                    builder.Append('"');
                    index++;
                }
                else
                {
                    quoted = !quoted;
                }
            }
            else if (character == ',' && !quoted)
            {
                values.Add(builder.ToString().Trim());
                builder.Clear();
            }
            else
            {
                builder.Append(character);
            }
        }

        values.Add(builder.ToString().Trim());
        return values;
    }
}
