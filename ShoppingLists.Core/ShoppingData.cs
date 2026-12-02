namespace ShoppingLists.Core;

/// <summary>Everything that is persisted.</summary>
public class ShoppingData
{
    public List<ShoppingItem> Items { get; set; } = new();
    public List<PurchaseRecord> Purchases { get; set; } = new();

    /// <summary>Every name ever entered, keyed by <see cref="NameKey.Of"/>; the value is the most recently used spelling.</summary>
    public Dictionary<string, string> KnownNames { get; set; } = new();
}
