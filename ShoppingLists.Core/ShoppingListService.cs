namespace ShoppingLists.Core;

/// <summary>All list operations; the UI talks only to this.</summary>
public class ShoppingListService
{
    private readonly IDataStore _store;
    private readonly Func<DateTime> _now;

    public ShoppingData Data { get; private set; } = new();
    public TimeSpan Period { get; set; } = LikelihoodRanker.DefaultPeriod;
    public int MaxSuggestions { get; set; } = LikelihoodRanker.DefaultMax;

    public ShoppingListService(IDataStore store, Func<DateTime>? now = null)
    {
        _store = store;
        _now = now ?? (() => DateTime.Now);
    }

    public async Task LoadAsync() => Data = await _store.LoadAsync();
    public Task SaveAsync() => _store.SaveAsync(Data);

    public IReadOnlyList<ShoppingItem> Items => Data.Items;

    public ShoppingItem? AddItem(string? name, string? remark)
    {
        var clean = NameKey.Clean(name);
        if (clean.Length == 0) return null;
        var item = new ShoppingItem { Name = clean, Remark = (remark ?? "").Trim() };
        Data.Items.Add(item);
        Remember(clean);
        return item;
    }

    /// <summary>Bought items are locked until unticked.</summary>
    public bool UpdateItem(Guid id, string? name, string? remark)
    {
        var item = Find(id);
        if (item is null || item.IsBought) return false;
        var clean = NameKey.Clean(name);
        if (clean.Length == 0) return false;
        item.Name = clean;
        item.Remark = (remark ?? "").Trim();
        Remember(clean);
        return true;
    }

    /// <summary>Reorders the list to match <paramref name="orderedIds"/>; ids not listed keep their relative order at the end.</summary>
    public void SetOrder(IEnumerable<Guid> orderedIds)
    {
        var rank = orderedIds.Select((id, i) => (id, i)).ToDictionary(t => t.id, t => t.i);
        Data.Items = Data.Items
            .Select((item, i) => (item, key: rank.TryGetValue(item.Id, out var r) ? r : rank.Count + i))
            .OrderBy(t => t.key)
            .Select(t => t.item)
            .ToList();
    }

    /// <summary>Removes the item from the list; its purchase history is kept.</summary>
    public bool DeleteItem(Guid id) => Data.Items.RemoveAll(i => i.Id == id) > 0;

    /// <summary>Ticking records a purchase now; unticking removes that record.</summary>
    public bool SetBought(Guid id, bool bought)
    {
        var item = Find(id);
        if (item is null || item.IsBought == bought) return false;
        item.IsBought = bought;
        if (bought)
        {
            item.BoughtAt = _now();
            Data.Purchases.Add(new PurchaseRecord { ItemId = id, Name = item.Name, Date = item.BoughtAt.Value });
        }
        else
        {
            item.BoughtAt = null;
            Data.Purchases.RemoveAll(p => p.ItemId == id);
        }
        return true;
    }

    /// <summary>Previously entered names containing <paramref name="input"/>, best match first.</summary>
    public IReadOnlyList<string> GetCompletions(string? input) =>
        NameMatcher.Match(Data.KnownNames.Values, input);

    /// <summary>Most-likely-needed items that are not already on the list, best first.</summary>
    public IReadOnlyList<string> GetSuggestions()
    {
        var onList = Data.Items.Select(i => NameKey.Of(i.Name)).ToHashSet();
        return LikelihoodRanker.Rank(Data.Purchases, _now(), Period)
            .Where(r => !onList.Contains(r.Key))
            .Take(MaxSuggestions)
            .Select(r => Data.KnownNames.TryGetValue(r.Key, out var display) ? display : r.Key)
            .ToList();
    }

    private ShoppingItem? Find(Guid id) => Data.Items.FirstOrDefault(i => i.Id == id);

    private void Remember(string cleanName) => Data.KnownNames[NameKey.Of(cleanName)] = cleanName;
}
