using ShoppingLists.Core;

namespace ShoppingLists.Core.Tests;

public class ShoppingListServiceTests
{
    private sealed class MemoryStore : IDataStore
    {
        public ShoppingData Saved = new();
        public int SaveCount;
        public Task<ShoppingData> LoadAsync() => Task.FromResult(Saved);
        public Task SaveAsync(ShoppingData data) { Saved = data; SaveCount++; return Task.CompletedTask; }
    }

    private static DateTime _now = new(2026, 12, 2, 9, 0, 0);

    private static ShoppingListService NewService() => new(new MemoryStore(), () => _now);

    [Fact]
    public void AddCleansNameAndRemembersIt()
    {
        var svc = NewService();
        var item = svc.AddItem("  full   cream  milk ", " 2L ");

        Assert.NotNull(item);
        Assert.Equal("full cream milk", item!.Name);
        Assert.Equal("2L", item.Remark);
        Assert.Equal(new[] { "full cream milk" }, svc.GetCompletions("cream"));
    }

    [Fact]
    public void BlankNameIsRejected()
    {
        var svc = NewService();
        Assert.Null(svc.AddItem("   ", "x"));
        Assert.Empty(svc.Items);
    }

    [Fact]
    public void TickRecordsPurchaseAndUntickRemovesIt()
    {
        var svc = NewService();
        var item = svc.AddItem("milk", "")!;

        Assert.True(svc.SetBought(item.Id, true));
        Assert.True(item.IsBought);
        Assert.Equal(_now, item.BoughtAt);
        Assert.Single(svc.Current.Purchases);

        Assert.True(svc.SetBought(item.Id, false));
        Assert.False(item.IsBought);
        Assert.Null(item.BoughtAt);
        Assert.Empty(svc.Current.Purchases);
    }

    [Fact]
    public void BoughtItemCannotBeEdited()
    {
        var svc = NewService();
        var item = svc.AddItem("milk", "")!;
        svc.SetBought(item.Id, true);

        Assert.False(svc.UpdateItem(item.Id, "cream", ""));
        Assert.Equal("milk", item.Name);
    }

    [Fact]
    public void DeletingKeepsPurchaseHistory()
    {
        var svc = NewService();
        var item = svc.AddItem("milk", "")!;
        svc.SetBought(item.Id, true);

        Assert.True(svc.DeleteItem(item.Id));
        Assert.Empty(svc.Items);
        Assert.Single(svc.Current.Purchases);
        Assert.Contains("milk", svc.GetCompletions("mi"));
    }

    [Fact]
    public void SuggestionsExcludeItemsAlreadyOnListAndUseLatestSpelling()
    {
        var svc = NewService();
        foreach (var daysAgo in new[] { 30, 20, 10 })
        {
            _now = new DateTime(2026, 12, 2).AddDays(-daysAgo);
            var milk = svc.AddItem("milk", "")!; svc.SetBought(milk.Id, true); svc.DeleteItem(milk.Id);
            var bread = svc.AddItem("bread", "")!; svc.SetBought(bread.Id, true); svc.DeleteItem(bread.Id);
        }
        _now = new DateTime(2026, 12, 2);
        svc.AddItem("Milk", "");   // currently on list, newest spelling

        var suggestions = svc.GetSuggestions();
        Assert.Equal(new[] { "bread" }, suggestions);

        svc.DeleteItem(svc.Items[0].Id);
        Assert.Equal(new[] { "bread", "Milk" }, svc.GetSuggestions());
    }

    [Fact]
    public void SetOrderReordersItems()
    {
        var svc = NewService();
        var a = svc.AddItem("a", "")!;
        var b = svc.AddItem("b", "")!;
        var c = svc.AddItem("c", "")!;

        svc.SetOrder(new[] { c.Id, a.Id });   // b not listed: goes after the listed ones

        Assert.Equal(new[] { "c", "a", "b" }, svc.Items.Select(i => i.Name));
    }

    [Fact]
    public void SuggestionsAreCapped()
    {
        var svc = NewService() ;
        svc.MaxSuggestions = 3;
        for (var i = 0; i < 10; i++)
        {
            var item = svc.AddItem($"item{i}", "")!;
            svc.SetBought(item.Id, true);
            svc.DeleteItem(item.Id);
        }
        Assert.Equal(3, svc.GetSuggestions().Count);
    }

    [Fact]
    public async Task JsonStoreRoundTrips()
    {
        var path = Path.Combine(Path.GetTempPath(), "shoppinglists-test-" + Guid.NewGuid() + ".json");
        try
        {
            var svc = new ShoppingListService(new JsonFileStore(path), () => _now);
            var item = svc.AddItem("milk", "2L")!;
            svc.SetBought(item.Id, true);
            await svc.SaveAsync();

            var reloaded = new ShoppingListService(new JsonFileStore(path), () => _now);
            await reloaded.LoadAsync();
            Assert.Single(reloaded.Items);
            Assert.Equal("milk", reloaded.Items[0].Name);
            Assert.True(reloaded.Items[0].IsBought);
            Assert.Single(reloaded.Current.Purchases);
            Assert.Equal(new[] { "milk" }, reloaded.GetCompletions("il"));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
