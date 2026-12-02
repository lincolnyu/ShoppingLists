namespace ShoppingLists.Core;

/// <summary>Ranks previously purchased items by how likely they are needed again.</summary>
public static class LikelihoodRanker
{
    public static readonly TimeSpan DefaultPeriod = TimeSpan.FromDays(90);
    public const int DefaultMax = 20;

    public record Ranked(string Key, double Likelihood, DateTime LastPurchase);

    /// <summary>
    /// For each item: with purchases B1..Bn inside <paramref name="period"/> and B0 the purchase before B1,
    /// frequency p = n / days(Bn - B0); the chance it has still not been needed is L = (1 - p)^days(now - Bn).
    /// Items are returned in ascending L (most likely needed first).
    /// </summary>
    /// <remarks>
    /// Edge cases not covered by the formula:
    /// no B0 exists: p = (n - 1) / days(Bn - B1), so a single ever purchase gives p = 0;
    /// the day span is floored at 1 day; p is capped at 1.
    /// </remarks>
    public static IReadOnlyList<Ranked> Rank(IEnumerable<PurchaseRecord> purchases, DateTime now, TimeSpan period)
    {
        var cutoff = now - period;
        var result = new List<Ranked>();

        foreach (var group in purchases.GroupBy(r => NameKey.Of(r.Name)))
        {
            var dates = group.Select(r => r.Date).OrderBy(d => d).ToList();
            var last = dates[^1];
            var inPeriod = dates.Where(d => d >= cutoff).ToList();

            double p = 0;
            if (inPeriod.Count > 0)
            {
                var b1 = inPeriod[0];
                var bn = inPeriod[^1];
                var before = dates.Where(d => d < b1).ToList();

                double count;
                DateTime start;
                if (before.Count > 0)
                {
                    count = inPeriod.Count;
                    start = before[^1];
                }
                else
                {
                    count = inPeriod.Count - 1;
                    start = b1;
                }

                var days = Math.Max(1.0, (bn - start).TotalDays);
                p = Math.Clamp(count / days, 0, 1);
            }

            var since = Math.Max(0.0, (now - last).TotalDays);
            var likelihood = Math.Pow(1 - p, since);
            result.Add(new Ranked(group.Key, likelihood, last));
        }

        return result
            .OrderBy(r => r.Likelihood)
            .ThenBy(r => r.LastPurchase)
            .ThenBy(r => r.Key, StringComparer.Ordinal)
            .ToList();
    }
}
