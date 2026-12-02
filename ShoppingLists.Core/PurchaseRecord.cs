namespace ShoppingLists.Core;

/// <summary>A recorded purchase, created when an item is ticked off and removed when it is unticked.</summary>
public class PurchaseRecord
{
    public Guid ItemId { get; set; }
    public string Name { get; set; } = "";
    public DateTime Date { get; set; }
}
