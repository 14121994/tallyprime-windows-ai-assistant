namespace TallyPrimeAiAssistant.App.Services;

public sealed class AppPaths
{
    public string RootDirectory { get; init; } = string.Empty;
    public string SettingsPath { get; init; } = string.Empty;
    public string AuditPath { get; init; } = string.Empty;
    public string DuplicateInvoicesPath { get; init; } = string.Empty;
    public string LedgerItemMappingsPath { get; init; } = string.Empty;
    public string TdlDirectory { get; init; } = string.Empty;

    public static AppPaths Create()
    {
        var root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "TallyPrimeAiAssistant");

        return new AppPaths
        {
            RootDirectory = root,
            SettingsPath = Path.Combine(root, "settings.json"),
            AuditPath = Path.Combine(root, "audit.jsonl"),
            DuplicateInvoicesPath = Path.Combine(root, "duplicate-invoices.json"),
            LedgerItemMappingsPath = Path.Combine(root, "ledger-item-mappings.json"),
            TdlDirectory = Path.Combine(root, "tdl")
        };
    }
}
