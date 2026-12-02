namespace ShoppingLists.Core;

/// <summary>Case- and whitespace-insensitive identity of an item name.</summary>
public static class NameKey
{
    /// <summary>Trims and collapses internal whitespace.</summary>
    public static string Clean(string? name) =>
        string.Join(' ', (name ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    public static string Of(string? name) => Clean(name).ToLowerInvariant();
}
