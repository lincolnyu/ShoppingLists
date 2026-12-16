namespace ShoppingLists.Core;

/// <summary>All list operations; the UI talks only to this. Item operations act on the current list.</summary>
public class ShoppingListService
{
    private readonly IDataStore _store;
    private readonly Func<DateTime> _now;

    public ShoppingData Data { get; private set; }
    public TimeSpan Period { get; set; } = LikelihoodRanker.DefaultPeriod;
    public int MaxSuggestions { get; set; } = LikelihoodRanker.DefaultMax;

    public ShoppingListService(IDataStore store, Func<DateTime>? now = null)
    {
        _store = store;
        _now = now ?? (() => DateTime.Now);
        Data = new ShoppingData();
        Data.Normalize();
    }

    public async Task LoadAsync()
    {
        Data = await _store.LoadAsync();
        Data.Normalize();
    }

    public Task SaveAsync() => _store.SaveAsync(Data);

    // ---- Lists ----

    public IReadOnlyList<ItemList> Lists => Data.Lists;
    public ItemList Current => Data.Lists.First(l => l.Id == Data.CurrentListId);
    public IReadOnlyList<ShoppingItem> Items => Current.Items;

    public bool SelectList(Guid id)
    {
        if (Data.Lists.All(l => l.Id != id)) return false;
        Data.CurrentListId = id;
        return true;
    }

    /// <summary>Creates a list at the end and opens it.</summary>
    public ItemList? AddList(string? name)
    {
        var clean = NameKey.Clean(name);
        if (clean.Length == 0) return null;
        var list = new ItemList { Name = clean };
        Data.Lists.Add(list);
        Data.CurrentListId = list.Id;
        return list;
    }

    public bool RenameList(Guid id, string? name)
    {
        var list = FindList(id);
        var clean = NameKey.Clean(name);
        if (list is null || clean.Length == 0) return false;
        list.Name = clean;
        return true;
    }

    /// <summary>Copies the items (all unticked) into a new list right after the original and opens it. History is not copied.</summary>
    public ItemList? DuplicateList(Guid id)
    {
        var source = FindList(id);
        if (source is null) return null;
        var copy = new ItemList
        {
            Name = source.Name + " (copy)",
            TrackHistory = source.TrackHistory,
            Items = source.Items.Select(i => new ShoppingItem { Name = i.Name, Remark = i.Remark }).ToList(),
        };
        Data.Lists.Insert(Data.Lists.IndexOf(source) + 1, copy);
        Data.CurrentListId = copy.Id;
        return copy;
    }

    /// <summary>The last remaining list cannot be deleted. If the open list is deleted, its neighbour opens.</summary>
    public bool DeleteList(Guid id)
    {
        var list = FindList(id);
        if (list is null || Data.Lists.Count <= 1) return false;
        var index = Data.Lists.IndexOf(list);
        Data.Lists.RemoveAt(index);
        if (Data.CurrentListId == id) Data.CurrentListId = Data.Lists[Math.Min(index, Data.Lists.Count - 1)].Id;
        return true;
    }

    /// <summary>Moves a list by <paramref name="delta"/> places (negative = up), clamped to the ends.</summary>
    public bool MoveList(Guid id, int delta)
    {
        var list = FindList(id);
        if (list is null) return false;
        var from = Data.Lists.IndexOf(list);
        var to = Math.Clamp(from + delta, 0, Data.Lists.Count - 1);
        if (from == to) return false;
        Data.Lists.RemoveAt(from);
        Data.Lists.Insert(to, list);
        return true;
    }

    public bool SetTrackHistory(Guid id, bool track)
    {
        var list = FindList(id);
        if (list is null || list.TrackHistory == track) return false;
        list.TrackHistory = track;
        return true;
    }

    /// <summary>Removes ticked items from the current list (after a shop). Purchase history is kept.</summary>
    public int ClearTicked() => Current.Items.RemoveAll(i => i.IsBought);

    /// <summary>Unticks everything in the current list (reusable checklist). Recorded purchases are kept, as they did happen.</summary>
    public int ResetList()
    {
        var count = 0;
        foreach (var item in Current.Items.Where(i => i.IsBought))
        {
            item.IsBought = false;
            item.BoughtAt = null;
            count++;
        }
        return count;
    }

    // ---- Items in the current list ----

    public ShoppingItem? AddItem(string? name, string? remark)
    {
        var clean = NameKey.Clean(name);
        if (clean.Length == 0) return null;
        var item = new ShoppingItem { Name = clean, Remark = (remark ?? "").Trim() };
        Current.Items.Add(item);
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

    /// <summary>Reorders the current list to match <paramref name="orderedIds"/>; ids not listed keep their relative order at the end.</summary>
    public void SetOrder(IEnumerable<Guid> orderedIds)
    {
        var rank = orderedIds.Select((id, i) => (id, i)).ToDictionary(t => t.id, t => t.i);
        Current.Items = Current.Items
            .Select((item, i) => (item, key: rank.TryGetValue(item.Id, out var r) ? r : rank.Count + i))
            .OrderBy(t => t.key)
            .Select(t => t.item)
            .ToList();
    }

    /// <summary>Removes the item from the list; its purchase history is kept.</summary>
    public bool DeleteItem(Guid id) => Current.Items.RemoveAll(i => i.Id == id) > 0;

    /// <summary>Ticking records a purchase now (if the list tracks history); unticking removes that record.</summary>
    public bool SetBought(Guid id, bool bought)
    {
        var list = Current;
        var item = Find(id);
        if (item is null || item.IsBought == bought) return false;
        item.IsBought = bought;
        if (bought)
        {
            item.BoughtAt = _now();
            if (list.TrackHistory)
                list.Purchases.Add(new PurchaseRecord { ItemId = id, Name = item.Name, Date = item.BoughtAt.Value });
        }
        else
        {
            // Only the record of this tick; earlier purchases of the same item (before a reset) stay.
            var boughtAt = item.BoughtAt;
            list.Purchases.RemoveAll(p => p.ItemId == id && p.Date == boughtAt);
            item.BoughtAt = null;
        }
        return true;
    }

    /// <summary>Previously entered names (from any list) containing <paramref name="input"/>, best match first.</summary>
    public IReadOnlyList<string> GetCompletions(string? input) =>
        NameMatcher.Match(Data.KnownNames.Values, input);

    /// <summary>Most-likely-needed items of the current list that are not already on it, best first. Empty if the list does not track history.</summary>
    public IReadOnlyList<string> GetSuggestions()
    {
        var list = Current;
        if (!list.TrackHistory) return Array.Empty<string>();
        var onList = list.Items.Select(i => NameKey.Of(i.Name)).ToHashSet();
        return LikelihoodRanker.Rank(list.Purchases, _now(), Period)
            .Where(r => !onList.Contains(r.Key))
            .Take(MaxSuggestions)
            .Select(r => Data.KnownNames.TryGetValue(r.Key, out var display) ? display : r.Key)
            .ToList();
    }

    private ItemList? FindList(Guid id) => Data.Lists.FirstOrDefault(l => l.Id == id);

    private ShoppingItem? Find(Guid id) => Current.Items.FirstOrDefault(i => i.Id == id);

    private void Remember(string cleanName) => Data.KnownNames[NameKey.Of(cleanName)] = cleanName;
}
