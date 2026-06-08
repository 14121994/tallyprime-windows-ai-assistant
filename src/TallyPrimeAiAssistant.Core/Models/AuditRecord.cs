namespace TallyPrimeAiAssistant.Core.Models;

public sealed class AuditRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.Now;
    public string UserText { get; set; } = string.Empty;
    public string PlanTitle { get; set; } = string.Empty;
    public AssistantToolKind ToolKind { get; set; }
    public bool RequiredApproval { get; set; }
    public bool Approved { get; set; }
    public string RequestXml { get; set; } = string.Empty;
    public string ResponseText { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string Error { get; set; } = string.Empty;
}
