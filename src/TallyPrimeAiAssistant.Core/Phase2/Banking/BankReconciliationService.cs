using TallyPrimeAiAssistant.Core.Models;

namespace TallyPrimeAiAssistant.Core.Phase2.Banking;

public sealed class BankReconciliationService
{
    private readonly BankStatementParser _parser;

    public BankReconciliationService(BankStatementParser? parser = null)
    {
        _parser = parser ?? new BankStatementParser();
    }

    public async Task<BankReconciliationResult> ReconcileCsvAsync(
        string path,
        AssistantSettings settings,
        IReadOnlyList<BankVoucherSummary>? existingVouchers = null,
        CancellationToken cancellationToken = default)
    {
        var entries = await _parser.ParseCsvAsync(path, cancellationToken);
        var result = new BankReconciliationResult { SourcePath = path };

        foreach (var entry in entries)
        {
            var match = FindVoucherMatch(entry, existingVouchers ?? []);
            if (match is not null)
            {
                entry.MatchStatus = "Matched";
                entry.MatchedVoucher = $"{match.VoucherType} {match.VoucherNumber} {match.PartyLedgerName}".Trim();
                entry.SuggestedLedger = match.PartyLedgerName;
                entry.SuggestedVoucherType = match.VoucherType;
            }
            else
            {
                entry.MatchStatus = "Suggested";
                entry.SuggestedLedger = GuessCounterpartyLedger(entry);
                entry.SuggestedVoucherType = entry.IsDebit ? "Payment" : "Receipt";
            }

            result.Entries.Add(entry);
        }

        foreach (var duplicateGroup in result.Entries
                     .GroupBy(entry => BuildDuplicateKey(entry))
                     .Where(group => group.Count() > 1))
        {
            result.Issues.Add(new BankReconciliationIssue
            {
                Severity = "Warning",
                Message = $"Possible duplicate bank statement entries: {duplicateGroup.Key}"
            });
        }

        if (result.Entries.Count == 0)
        {
            result.Issues.Add(new BankReconciliationIssue { Severity = "Warning", Message = "No bank entries were detected in the CSV." });
        }
        else
        {
            result.Issues.Add(new BankReconciliationIssue
            {
                Severity = "Info",
                Message = $"Loaded {result.Entries.Count} bank entries. Matched {result.MatchedEntries}; suggested {result.PaymentSuggestions} payments and {result.ReceiptSuggestions} receipts."
            });
        }

        return result;
    }

    public VoucherDraft CreateVoucherDraft(BankStatementEntry entry, AssistantSettings settings)
    {
        var voucher = new VoucherDraft
        {
            VoucherType = entry.IsDebit ? "Payment" : "Receipt",
            Date = entry.Date,
            PartyLedgerName = entry.SuggestedLedger,
            Narration = $"{entry.Description} {entry.Reference}".Trim()
        };

        if (entry.IsDebit)
        {
            voucher.LedgerLines.Add(new VoucherLedgerLine { LedgerName = entry.SuggestedLedger, Amount = entry.Amount, IsDebit = true });
            voucher.LedgerLines.Add(new VoucherLedgerLine { LedgerName = settings.Ledgers.DefaultBankLedger, Amount = entry.Amount, IsDebit = false });
        }
        else
        {
            voucher.LedgerLines.Add(new VoucherLedgerLine { LedgerName = settings.Ledgers.DefaultBankLedger, Amount = entry.Amount, IsDebit = true });
            voucher.LedgerLines.Add(new VoucherLedgerLine { LedgerName = entry.SuggestedLedger, Amount = entry.Amount, IsDebit = false });
        }

        return voucher;
    }

    private static string GuessCounterpartyLedger(BankStatementEntry entry)
    {
        var description = entry.Description.ToUpperInvariant();
        if (description.Contains("GST"))
        {
            return "GST Payable";
        }

        if (description.Contains("SALARY") || description.Contains("PAYROLL"))
        {
            return "Salary";
        }

        if (description.Contains("RENT"))
        {
            return "Rent";
        }

        if (description.Contains("BANK CHARGE") || description.Contains("CHARGES"))
        {
            return "Bank Charges";
        }

        if (description.Contains("INTEREST"))
        {
            return entry.IsDebit ? "Interest Paid" : "Interest Received";
        }

        return entry.IsDebit ? "Suspense Payments" : "Suspense Receipts";
    }

    private static BankVoucherSummary? FindVoucherMatch(BankStatementEntry entry, IReadOnlyList<BankVoucherSummary> vouchers)
    {
        return vouchers
            .Where(voucher => Math.Abs(voucher.Amount - entry.Amount) <= 1)
            .Where(voucher => Math.Abs(voucher.Date.DayNumber - entry.Date.DayNumber) <= 3)
            .OrderBy(voucher => Math.Abs(voucher.Date.DayNumber - entry.Date.DayNumber))
            .FirstOrDefault();
    }

    private static string BuildDuplicateKey(BankStatementEntry entry)
    {
        return $"{entry.Date:yyyyMMdd}|{entry.Reference}|{entry.Amount:0.00}|{entry.Description}".ToUpperInvariant();
    }
}
