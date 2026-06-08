using System.Collections.ObjectModel;

namespace TallyPrimeAiAssistant.Core.Phase2.Invoices;

public enum InvoiceVoucherDirection
{
    Purchase,
    Sales
}

public sealed class OcrExtractionResult
{
    public string SourcePath { get; set; } = string.Empty;
    public string EngineName { get; set; } = string.Empty;
    public string RawText { get; set; } = string.Empty;
    public decimal MeanConfidence { get; set; }
    public bool Success { get; set; }
    public string Error { get; set; } = string.Empty;
}

public sealed class InvoiceOcrResult
{
    public string SourcePath { get; set; } = string.Empty;
    public string RawText { get; set; } = string.Empty;
    public decimal MeanOcrConfidence { get; set; }
    public decimal ParseConfidence { get; set; }
    public bool IsDuplicate { get; set; }
    public string DuplicateKey { get; set; } = string.Empty;
    public string DuplicateMessage { get; set; } = string.Empty;
    public string PartyName { get; set; } = string.Empty;
    public string PartyGstin { get; set; } = string.Empty;
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateOnly? InvoiceDate { get; set; }
    public decimal TaxableAmount { get; set; }
    public decimal CgstAmount { get; set; }
    public decimal SgstAmount { get; set; }
    public decimal IgstAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public ObservableCollection<InvoiceLineItem> Items { get; } = new();
    public ObservableCollection<ExtractionFieldReview> Fields { get; } = new();
    public ObservableCollection<GstCheckMessage> GstChecks { get; } = new();

    public decimal TaxAmount => CgstAmount + SgstAmount + IgstAmount;
    public bool HasCriticalIssues => GstChecks.Any(check => check.Severity == GstCheckSeverity.Error) || IsDuplicate;
}

public sealed class ExtractionFieldReview
{
    public string Field { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public decimal Confidence { get; set; }
    public bool NeedsReview { get; set; }
}

public sealed class InvoiceLineItem
{
    public string Description { get; set; } = string.Empty;
    public string HsnOrSac { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal Rate { get; set; }
    public decimal TaxableAmount { get; set; }
    public decimal TaxRate { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public string MappedLedger { get; set; } = string.Empty;
    public string MappedStockItem { get; set; } = string.Empty;
    public decimal Confidence { get; set; }
}

public enum GstCheckSeverity
{
    Info,
    Warning,
    Error
}

public sealed class GstCheckMessage
{
    public GstCheckSeverity Severity { get; set; }
    public string Message { get; set; } = string.Empty;
}

public sealed class DuplicateInvoiceRecord
{
    public string Key { get; set; } = string.Empty;
    public string PartyName { get; set; } = string.Empty;
    public string PartyGstin { get; set; } = string.Empty;
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateOnly? InvoiceDate { get; set; }
    public decimal TotalAmount { get; set; }
    public string SourcePath { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.Now;
}

public sealed class LedgerItemMapping
{
    public string Alias { get; set; } = string.Empty;
    public string LedgerName { get; set; } = string.Empty;
    public string StockItemName { get; set; } = string.Empty;
}
