using System.Collections.ObjectModel;

namespace TallyPrimeAiAssistant.Core.Models;

public enum AssistantToolKind
{
    None,
    CheckConnection,
    ListCompanies,
    ListLedgers,
    ExportReport,
    CreateLedger,
    CreateVoucher
}

public sealed class AssistantPlan
{
    public AssistantToolKind ToolKind { get; set; } = AssistantToolKind.None;
    public string Title { get; set; } = "No action";
    public string Summary { get; set; } = string.Empty;
    public bool RequiresApproval { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string ReportName { get; set; } = string.Empty;
    public LedgerDraft? Ledger { get; set; }
    public VoucherDraft? Voucher { get; set; }
    public ObservableCollection<PlanField> Fields { get; } = new();

    public static AssistantPlan Unsupported(string userText)
    {
        return new AssistantPlan
        {
            ToolKind = AssistantToolKind.None,
            Title = "Needs clarification",
            Summary = $"I could not confidently map this request to a Tally action: \"{userText}\""
        };
    }
}

public sealed class PlanField
{
    public string Name { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}
