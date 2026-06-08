namespace TallyPrimeAiAssistant.Core.Phase2.Tdl;

public sealed class TdlExtensionService
{
    public IReadOnlyList<TdlExtensionTemplate> GetTemplates()
    {
        return
        [
            new TdlExtensionTemplate
            {
                Name = "AI Assistant Ledger Export",
                FileName = "ai-assistant-ledger-export.tdl",
                Description = "Adds a reusable collection that exposes ledger name, parent, GSTIN, and closing balance.",
                Content = LedgerCollectionTdl
            },
            new TdlExtensionTemplate
            {
                Name = "AI Assistant Stock Export",
                FileName = "ai-assistant-stock-export.tdl",
                Description = "Adds a stock-item collection with reorder and closing quantity fields for inventory intelligence.",
                Content = StockCollectionTdl
            },
            new TdlExtensionTemplate
            {
                Name = "AI Assistant Voucher Export",
                FileName = "ai-assistant-voucher-export.tdl",
                Description = "Adds a voucher collection for future deeper reconciliation workflows.",
                Content = VoucherCollectionTdl
            }
        ];
    }

    public async Task<IReadOnlyList<string>> ExportAllAsync(string directory, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(directory);
        var written = new List<string>();
        foreach (var template in GetTemplates())
        {
            var path = Path.Combine(directory, template.FileName);
            await File.WriteAllTextAsync(path, template.Content, cancellationToken);
            written.Add(path);
        }

        return written;
    }

    private const string LedgerCollectionTdl = """
                                               [Collection: AIAssistantLedgers]
                                                   Type        : Ledger
                                                   Fetch       : Name, Parent, ClosingBalance, PartyGSTIN, LedgerContact, LedMailingDetails

                                               [System: Formula]
                                                   AIAssistantLedgerName : $Name
                                               """;

    private const string StockCollectionTdl = """
                                              [Collection: AIAssistantStockItems]
                                                  Type        : Stock Item
                                                  Fetch       : Name, Parent, BaseUnits, ClosingBalance, ClosingValue, ReorderDetails

                                              [System: Formula]
                                                  AIAssistantStockName : $Name
                                              """;

    private const string VoucherCollectionTdl = """
                                                [Collection: AIAssistantVouchers]
                                                    Type        : Voucher
                                                    Fetch       : Date, VoucherTypeName, VoucherNumber, PartyLedgerName, LedgerEntries, Amount

                                                [System: Formula]
                                                    AIAssistantVoucherNumber : $VoucherNumber
                                                """;
}
