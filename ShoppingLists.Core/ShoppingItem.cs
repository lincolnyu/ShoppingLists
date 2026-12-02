namespace ShoppingLists.Core;

/// <summary>One line on the shopping list.</summary>
public class ShoppingItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Remark { get; set; } = "";
    public bool IsBought { get; set; }
    public DateTime? BoughtAt { get; set; }
}
