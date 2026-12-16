using System.Text.Json.Serialization;

namespace ShoppingLists.Core;

/// <summary>One named list (groceries, a reusable checklist, ...) with its own purchase history.</summary>
public class ItemList
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";

    /// <summary>When on, ticking records a purchase and "likely" suggestions are shown. Off suits checklists.</summary>
    public bool TrackHistory { get; set; } = true;

    public List<ShoppingItem> Items { get; set; } = new();
    public List<PurchaseRecord> Purchases { get; set; } = new();

    [JsonIgnore] public int TickedCount => Items.Count(i => i.IsBought);
}
