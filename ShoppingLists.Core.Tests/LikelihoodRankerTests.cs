using ShoppingLists.Core;

namespace ShoppingLists.Core.Tests;

public class LikelihoodRankerTests
{
    private static readonly DateTime Now = new(2026, 12, 2, 12, 0, 0);
    private static readonly TimeSpan Period = TimeSpan.FromDays(90);

    private static PurchaseRecord P(string name, int daysAgo) =>
        new() { ItemId = Guid.NewGuid(), Name = name, Date = Now.AddDays(-daysAgo) };

    [Fact]
    public void FrequencyUsesPurchaseBeforePeriodAsB0()
    {
        // B0 = 100 days ago (outside period), B1..B3 = 60, 30, 10 days ago -> p = 3 / 90, L = (1-1/30)^10
        var records = new[] { P("milk", 100), P("milk", 60), P("milk", 30), P("milk", 10) };
        var ranked = LikelihoodRanker.Rank(records, Now, Period);

        var expected = Math.Pow(1 - 3.0 / 90, 10);
        Assert.Single(ranked);
        Assert.Equal(expected, ranked[0].Likelihood, 10);
    }

    [Fact]
    public void WithoutB0UsesIntervalsBetweenPurchasesInPeriod()
    {
        // B1..B3 = 60, 30, 10 days ago, no earlier purchase -> p = 2 / 50
        var records = new[] { P("eggs", 60), P("eggs", 30), P("eggs", 10) };
        var ranked = LikelihoodRanker.Rank(records, Now, Period);

        Assert.Equal(Math.Pow(1 - 2.0 / 50, 10), ranked[0].Likelihood, 10);
    }

    [Fact]
    public void SinglePurchaseEverHasLikelihoodOne()
    {
        var ranked = LikelihoodRanker.Rank(new[] { P("saffron", 5) }, Now, Period);
        Assert.Equal(1.0, ranked[0].Likelihood);
    }

    [Fact]
    public void NoPurchaseInPeriodHasLikelihoodOne()
    {
        var ranked = LikelihoodRanker.Rank(new[] { P("turkey", 300), P("turkey", 200) }, Now, Period);
        Assert.Equal(1.0, ranked[0].Likelihood);
    }

    [Fact]
    public void FrequentOverdueItemRanksFirst()
    {
        var records = new List<PurchaseRecord>();
        // bread: every 3 days, last bought 6 days ago -> very likely needed
        for (var d = 90; d >= 6; d -= 3) records.Add(P("bread", d));
        // rice: every 30 days, last bought 2 days ago
        for (var d = 92; d >= 2; d -= 30) records.Add(P("rice", d));
        // caviar: once ever
        records.Add(P("caviar", 40));

        var ranked = LikelihoodRanker.Rank(records, Now, Period).Select(r => r.Key).ToList();
        Assert.Equal(new[] { "bread", "rice", "caviar" }, ranked);
    }

    [Fact]
    public void GroupsNamesCaseInsensitively()
    {
        var ranked = LikelihoodRanker.Rank(new[] { P("Milk", 20), P("milk ", 10), P("MILK", 5) }, Now, Period);
        Assert.Single(ranked);
        Assert.Equal("milk", ranked[0].Key);
    }

    [Fact]
    public void MultiplePurchasesSameDayDoNotBlowUp()
    {
        var ranked = LikelihoodRanker.Rank(new[] { P("gum", 1), P("gum", 1), P("gum", 1) }, Now, Period);
        Assert.InRange(ranked[0].Likelihood, 0, 1);
    }
}
