using System.Text.Json.Serialization;

namespace ShoppingLists.Core;

/// <summary>Everything that is persisted.</summary>
public class ShoppingData
{
    public const string DefaultListName = "Shopping";

    public int Version { get; set; } = 2;

    /// <summary>All lists in the user's order.</summary>
    public List<ItemList> Lists { get; set; } = new();

    /// <summary>The list that is open (reopened on next launch).</summary>
    public Guid? CurrentListId { get; set; }

    /// <summary>Every name ever entered in any list, keyed by <see cref="NameKey.Of"/>; the value is the most recently used spelling.</summary>
    public Dictionary<string, string> KnownNames { get; set; } = new();

    /// <summary>Version 1 (single list) items; only read for migration.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<ShoppingItem>? Items { get; set; }

    /// <summary>Version 1 (single list) purchases; only read for migration.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<PurchaseRecord>? Purchases { get; set; }

    /// <summary>Migrates version 1 data into a list and guarantees at least one list and a valid current list.</summary>
    public void Normalize()
    {
        if (Items is { Count: > 0 } || Purchases is { Count: > 0 })
        {
            Lists.Insert(0, new ItemList
            {
                Name = DefaultListName,
                Items = Items ?? new(),
                Purchases = Purchases ?? new(),
            });
        }
        Items = null;
        Purchases = null;
        Version = 2;

        if (Lists.Count == 0) Lists.Add(new ItemList { Name = DefaultListName });
        if (CurrentListId is null || Lists.All(l => l.Id != CurrentListId)) CurrentListId = Lists[0].Id;
    }
}
