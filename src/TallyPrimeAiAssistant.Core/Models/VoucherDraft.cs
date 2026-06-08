namespace TallyPrimeAiAssistant.Core.Models;

public sealed class VoucherDraft
{
    public string VoucherType { get; set; } = "Sales";
    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public string VoucherNumber { get; set; } = string.Empty;
    public string PartyLedgerName { get; set; } = string.Empty;
    public string Narration { get; set; } = string.Empty;
    public List<VoucherLedgerLine> LedgerLines { get; } = new();

    public decimal TotalDebit => LedgerLines.Where(line => line.IsDebit).Sum(line => Math.Abs(line.Amount));
    public decimal TotalCredit => LedgerLines.Where(line => !line.IsDebit).Sum(line => Math.Abs(line.Amount));
    public bool IsBalanced => TotalDebit == TotalCredit && TotalDebit > 0;
}

public sealed class VoucherLedgerLine
{
    public string LedgerName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public bool IsDebit { get; set; }
    public string BillReference { get; set; } = string.Empty;
}
