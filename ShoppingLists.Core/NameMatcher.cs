namespace ShoppingLists.Core;

/// <summary>Substring autocompletion over previously entered names.</summary>
public static class NameMatcher
{
    /// <summary>
    /// Returns the names containing <paramref name="input"/> (case-insensitive, at any position),
    /// ordered by the position of the match and then alphabetically.
    /// </summary>
    public static IReadOnlyList<string> Match(IEnumerable<string> names, string? input)
    {
        var needle = NameKey.Clean(input);
        if (needle.Length == 0) return Array.Empty<string>();

        return names
            .Select(n => (Name: n, Pos: n.IndexOf(needle, StringComparison.OrdinalIgnoreCase)))
            .Where(t => t.Pos >= 0)
            .OrderBy(t => t.Pos)
            .ThenBy(t => t.Name, StringComparer.OrdinalIgnoreCase)
            .Select(t => t.Name)
            .ToList();
    }
}
