namespace TallyPrimeAiAssistant.Core.Models;

public sealed class LedgerDraft
{
    public string Name { get; set; } = string.Empty;
    public string Parent { get; set; } = "Sundry Debtors";
    public string MailingName { get; set; } = string.Empty;
    public string GstRegistrationType { get; set; } = string.Empty;
    public string Gstin { get; set; } = string.Empty;
    public string StateName { get; set; } = string.Empty;
    public string CountryName { get; set; } = "India";
    public string OpeningBalance { get; set; } = string.Empty;
}

public sealed class LedgerInfo
{
    public string Name { get; set; } = string.Empty;
    public string Parent { get; set; } = string.Empty;
    public string ClosingBalance { get; set; } = string.Empty;
}
