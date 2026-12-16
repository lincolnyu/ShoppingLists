using ShoppingLists.Core;

namespace ShoppingLists.ViewModels;

/// <summary>A collapsed list header: name plus ticked/total.</summary>
public class ListSummaryViewModel
{
    public ListSummaryViewModel(ItemList list)
    {
        Id = list.Id;
        Name = list.Name;
        Summary = MainViewModel.Summarize(list);
    }

    public Guid Id { get; }
    public string Name { get; }
    public string Summary { get; }
}
