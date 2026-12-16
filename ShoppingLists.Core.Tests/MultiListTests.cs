using ShoppingLists.Core;

namespace ShoppingLists.Core.Tests;

public class MultiListTests
{
    private sealed class MemoryStore : IDataStore
    {
        public ShoppingData Saved = new();
        public Task<ShoppingData> LoadAsync() => Task.FromResult(Saved);
        public Task SaveAsync(ShoppingData data) { Saved = data; return Task.CompletedTask; }
    }

    private static readonly DateTime Now = new(2026, 12, 16, 9, 0, 0);

    private static ShoppingListService NewService(ShoppingData? data = null) =>
        new(new MemoryStore { Saved = data ?? new ShoppingData() }, () => Now);

    [Fact]
    public void NewServiceHasOneDefaultList()
    {
        var svc = NewService();
        Assert.Single(svc.Lists);
        Assert.Equal(ShoppingData.DefaultListName, svc.Current.Name);
    }

    [Fact]
    public async Task Version1DataMigratesIntoDefaultList()
    {
        var path = Path.Combine(Path.GetTempPath(), "likelylist-v1-" + Guid.NewGuid() + ".json");
        try
        {
            var itemId = Guid.NewGuid();
            await File.WriteAllTextAsync(path, $$"""
                {
                  "Items": [ { "Id": "{{itemId}}", "Name": "milk", "Remark": "2L", "IsBought": false, "BoughtAt": null } ],
                  "Purchases": [ { "ItemId": "{{Guid.NewGuid()}}", "Name": "bread", "Date": "2026-11-01T10:00:00" } ],
                  "KnownNames": { "milk": "milk", "bread": "bread" }
                }
                """);

            var svc = new ShoppingListService(new JsonFileStore(path), () => Now);
            await svc.LoadAsync();

            Assert.Single(svc.Lists);
            Assert.Equal(ShoppingData.DefaultListName, svc.Current.Name);
            Assert.Equal(itemId, svc.Items.Single().Id);
            Assert.Single(svc.Current.Purchases);
            Assert.Equal(new[] { "bread" }, svc.GetSuggestions());

            await svc.SaveAsync();
            using (var doc = System.Text.Json.JsonDocument.Parse(await File.ReadAllTextAsync(path)))
            {
                Assert.False(doc.RootElement.TryGetProperty("Items", out _));      // legacy fields are not written back
                Assert.False(doc.RootElement.TryGetProperty("Purchases", out _));
                Assert.Equal(2, doc.RootElement.GetProperty("Version").GetInt32());
            }

            var reloaded = new ShoppingListService(new JsonFileStore(path), () => Now);
            await reloaded.LoadAsync();
            Assert.Single(reloaded.Lists);
            Assert.Single(reloaded.Items);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void ItemsAndHistoryAreScopedPerListButCompletionsAreShared()
    {
        var svc = NewService();
        var groceries = svc.Current;
        var milk = svc.AddItem("milk", "")!;
        svc.SetBought(milk.Id, true);
        svc.DeleteItem(milk.Id);

        var packing = svc.AddList("Packing")!;
        Assert.Same(packing, svc.Current);
        Assert.Empty(svc.Items);
        Assert.Empty(svc.GetSuggestions());          // milk history belongs to groceries
        Assert.Equal(new[] { "milk" }, svc.GetCompletions("mi"));

        svc.SelectList(groceries.Id);
        Assert.Equal(new[] { "milk" }, svc.GetSuggestions());
    }

    [Fact]
    public void UntrackedListRecordsNoPurchasesAndSuggestsNothing()
    {
        var svc = NewService();
        svc.SetTrackHistory(svc.Current.Id, false);
        var item = svc.AddItem("passport", "")!;

        svc.SetBought(item.Id, true);

        Assert.True(item.IsBought);
        Assert.Empty(svc.Current.Purchases);
        Assert.Empty(svc.GetSuggestions());
    }

    [Fact]
    public void ResetUnticksButKeepsHistory()
    {
        var svc = NewService();
        var item = svc.AddItem("milk", "")!;
        svc.SetBought(item.Id, true);

        Assert.Equal(1, svc.ResetList());

        Assert.False(item.IsBought);
        Assert.Null(item.BoughtAt);
        Assert.Single(svc.Current.Purchases);
    }

    [Fact]
    public void UntickAfterResetRemovesOnlyTheLatestRecord()
    {
        var time = new DateTime(2026, 12, 1);
        var svc = new ShoppingListService(new MemoryStore(), () => time);
        var item = svc.AddItem("milk", "")!;
        svc.SetBought(item.Id, true);
        svc.ResetList();

        time = time.AddDays(7);
        svc.SetBought(item.Id, true);
        svc.SetBought(item.Id, false);

        Assert.Equal(new DateTime(2026, 12, 1), svc.Current.Purchases.Single().Date);
    }

    [Fact]
    public void ClearTickedRemovesTickedItemsOnly()
    {
        var svc = NewService();
        var milk = svc.AddItem("milk", "")!;
        svc.AddItem("bread", "");
        svc.SetBought(milk.Id, true);

        Assert.Equal(1, svc.ClearTicked());

        Assert.Equal(new[] { "bread" }, svc.Items.Select(i => i.Name));
        Assert.Single(svc.Current.Purchases);
    }

    [Fact]
    public void DuplicateCopiesItemsUntickedWithoutHistory()
    {
        var svc = NewService();
        var original = svc.Current;
        var tent = svc.AddItem("tent", "2 person")!;
        svc.SetBought(tent.Id, true);
        svc.AddList("Other");

        var copy = svc.DuplicateList(original.Id)!;

        Assert.Equal(new[] { original.Id, copy.Id }, svc.Lists.Take(2).Select(l => l.Id));
        Assert.Same(copy, svc.Current);
        Assert.Equal("Shopping (copy)", copy.Name);
        var copied = Assert.Single(copy.Items);
        Assert.Equal("tent", copied.Name);
        Assert.Equal("2 person", copied.Remark);
        Assert.False(copied.IsBought);
        Assert.NotEqual(tent.Id, copied.Id);
        Assert.Empty(copy.Purchases);
    }

    [Fact]
    public void LastListCannotBeDeletedAndDeletingCurrentOpensNeighbour()
    {
        var svc = NewService();
        var first = svc.Current;
        Assert.False(svc.DeleteList(first.Id));

        var second = svc.AddList("Second")!;
        var third = svc.AddList("Third")!;
        svc.SelectList(second.Id);

        Assert.True(svc.DeleteList(second.Id));
        Assert.Same(third, svc.Current);

        Assert.True(svc.DeleteList(third.Id));
        Assert.Same(first, svc.Current);
    }

    [Fact]
    public void MoveListClampsToEnds()
    {
        var svc = NewService();
        var a = svc.Current;
        var b = svc.AddList("B")!;
        var c = svc.AddList("C")!;

        Assert.True(svc.MoveList(c.Id, -1));
        Assert.Equal(new[] { a, c, b }, svc.Lists);
        Assert.False(svc.MoveList(a.Id, -1));
        Assert.True(svc.MoveList(a.Id, 5));
        Assert.Equal(new[] { c, b, a }, svc.Lists);
    }

    [Fact]
    public void RenameAndAddRejectBlankNames()
    {
        var svc = NewService();
        Assert.Null(svc.AddList("   "));
        Assert.False(svc.RenameList(svc.Current.Id, " "));
        Assert.True(svc.RenameList(svc.Current.Id, "  Groceries  "));
        Assert.Equal("Groceries", svc.Current.Name);
    }
}
