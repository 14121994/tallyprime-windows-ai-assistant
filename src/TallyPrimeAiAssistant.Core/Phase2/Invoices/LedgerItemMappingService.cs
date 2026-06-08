using System.Text.Json;
using TallyPrimeAiAssistant.Core.Models;

namespace TallyPrimeAiAssistant.Core.Phase2.Invoices;

public sealed class LedgerItemMappingService
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    private readonly string _path;

    public LedgerItemMappingService(string path)
    {
        _path = path;
    }

    public async Task<IReadOnlyList<LedgerItemMapping>> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_path))
        {
            return [];
        }

        await using var stream = File.OpenRead(_path);
        return await JsonSerializer.DeserializeAsync<List<LedgerItemMapping>>(stream, SerializerOptions, cancellationToken)
               ?? [];
    }

    public async Task SaveAsync(IReadOnlyList<LedgerItemMapping> mappings, CancellationToken cancellationToken = default)
    {
        var directory = Path.GetDirectoryName(_path);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await using var stream = File.Create(_path);
        await JsonSerializer.SerializeAsync(stream, mappings, SerializerOptions, cancellationToken);
    }

    public async Task ApplyMappingsAsync(InvoiceOcrResult invoice, AssistantSettings settings, CancellationToken cancellationToken = default)
    {
        var mappings = await LoadAsync(cancellationToken);
        foreach (var item in invoice.Items)
        {
            var mapping = FindMapping(item.Description, mappings);
            item.MappedLedger = string.IsNullOrWhiteSpace(mapping?.LedgerName)
                ? settings.Ledgers.DefaultInventoryPurchaseLedger
                : mapping.LedgerName;
            item.MappedStockItem = string.IsNullOrWhiteSpace(mapping?.StockItemName)
                ? item.Description
                : mapping.StockItemName;
        }
    }

    public async Task UpsertAsync(LedgerItemMapping mapping, CancellationToken cancellationToken = default)
    {
        var mappings = (await LoadAsync(cancellationToken)).ToList();
        var existing = mappings.FirstOrDefault(item => item.Alias.Equals(mapping.Alias, StringComparison.OrdinalIgnoreCase));
        if (existing is null)
        {
            mappings.Add(mapping);
        }
        else
        {
            existing.LedgerName = mapping.LedgerName;
            existing.StockItemName = mapping.StockItemName;
        }

        await SaveAsync(mappings, cancellationToken);
    }

    public static string GuessPartyLedger(InvoiceOcrResult invoice)
    {
        return string.IsNullOrWhiteSpace(invoice.PartyName)
            ? "Sundry Creditor/Debtor"
            : invoice.PartyName;
    }

    private static LedgerItemMapping? FindMapping(string description, IReadOnlyList<LedgerItemMapping> mappings)
    {
        return mappings
            .Where(mapping => !string.IsNullOrWhiteSpace(mapping.Alias))
            .OrderByDescending(mapping => mapping.Alias.Length)
            .FirstOrDefault(mapping => description.Contains(mapping.Alias, StringComparison.OrdinalIgnoreCase));
    }
}
