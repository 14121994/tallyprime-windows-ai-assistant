using System.Collections.ObjectModel;

namespace TallyPrimeAiAssistant.Core.Phase2.Banking;

public sealed class BankStatementEntry
{
    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public string Description { get; set; } = string.Empty;
    public string Reference { get; set; } = string.Empty;
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
    public decimal Balance { get; set; }
    public string SuggestedLedger { get; set; } = string.Empty;
    public string SuggestedVoucherType { get; set; } = string.Empty;
    public string MatchStatus { get; set; } = "Unmatched";
    public string MatchedVoucher { get; set; } = string.Empty;
    public decimal Amount => Debit > 0 ? Debit : Credit;
    public bool IsDebit => Debit > 0;
}

public sealed class BankReconciliationResult
{
    public string SourcePath { get; set; } = string.Empty;
    public ObservableCollection<BankStatementEntry> Entries { get; } = new();
    public ObservableCollection<BankReconciliationIssue> Issues { get; } = new();
    public int PaymentSuggestions => Entries.Count(entry => entry.IsDebit && !entry.MatchStatus.Equals("Matched", StringComparison.OrdinalIgnoreCase));
    public int ReceiptSuggestions => Entries.Count(entry => !entry.IsDebit && !entry.MatchStatus.Equals("Matched", StringComparison.OrdinalIgnoreCase));
    public int MatchedEntries => Entries.Count(entry => entry.MatchStatus.Equals("Matched", StringComparison.OrdinalIgnoreCase));
}

public sealed class BankReconciliationIssue
{
    public string Severity { get; set; } = "Info";
    public string Message { get; set; } = string.Empty;
}

public sealed class BankVoucherSummary
{
    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public string VoucherType { get; set; } = string.Empty;
    public string VoucherNumber { get; set; } = string.Empty;
    public string PartyLedgerName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}
