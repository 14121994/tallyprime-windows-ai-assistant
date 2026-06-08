namespace TallyPrimeAiAssistant.Core.Phase2.Inventory;

public sealed class InventoryInsightService
{
    public InventoryInsightResult BuildInsights(IReadOnlyList<StockItemInfo> stockItems)
    {
        var result = new InventoryInsightResult();

        foreach (var item in stockItems.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase))
        {
            result.Items.Add(item);

            if (item.ClosingQuantity < 0)
            {
                result.Insights.Add(new InventoryInsight
                {
                    Severity = "Error",
                    ItemName = item.Name,
                    Metric = $"Closing quantity {item.ClosingQuantity:0.##}",
                    Recommendation = "Review stock journal, sales entry, or physical stock mismatch."
                });
            }
            else if (item.ReorderLevel > 0 && item.ClosingQuantity <= item.ReorderLevel)
            {
                result.Insights.Add(new InventoryInsight
                {
                    Severity = "Warning",
                    ItemName = item.Name,
                    Metric = $"Closing quantity {item.ClosingQuantity:0.##}, reorder level {item.ReorderLevel:0.##}",
                    Recommendation = "Prepare a purchase suggestion or verify pending purchase orders."
                });
            }
            else if (item.ClosingQuantity == 0 && item.ClosingValue != 0)
            {
                result.Insights.Add(new InventoryInsight
                {
                    Severity = "Warning",
                    ItemName = item.Name,
                    Metric = $"Zero quantity with value {item.ClosingValue:0.00}",
                    Recommendation = "Review valuation or stock adjustment entries."
                });
            }
        }

        if (result.Insights.Count == 0 && stockItems.Count > 0)
        {
            result.Insights.Add(new InventoryInsight
            {
                Severity = "Info",
                ItemName = "All items",
                Metric = $"{stockItems.Count} stock items reviewed",
                Recommendation = "No reorder or negative stock issues were detected."
            });
        }

        return result;
    }
}
