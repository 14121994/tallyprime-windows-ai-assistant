using System.Collections.ObjectModel;

namespace TallyPrimeAiAssistant.Core.Phase2.Inventory;

public sealed class StockItemInfo
{
    public string Name { get; set; } = string.Empty;
    public string Group { get; set; } = string.Empty;
    public string BaseUnits { get; set; } = string.Empty;
    public decimal ClosingQuantity { get; set; }
    public decimal ClosingValue { get; set; }
    public decimal ReorderLevel { get; set; }
}

public sealed class InventoryInsight
{
    public string Severity { get; set; } = "Info";
    public string ItemName { get; set; } = string.Empty;
    public string Metric { get; set; } = string.Empty;
    public string Recommendation { get; set; } = string.Empty;
}

public sealed class InventoryInsightResult
{
    public ObservableCollection<StockItemInfo> Items { get; } = new();
    public ObservableCollection<InventoryInsight> Insights { get; } = new();
}
