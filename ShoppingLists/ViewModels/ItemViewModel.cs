using ShoppingLists.Core;

namespace ShoppingLists.ViewModels;

public class ItemViewModel : ObservableObject
{
    private readonly Action<ItemViewModel, bool> _onBoughtChanged;

    public ItemViewModel(ShoppingItem item, Action<ItemViewModel, bool> onBoughtChanged)
    {
        Item = item;
        _onBoughtChanged = onBoughtChanged;
    }

    public ShoppingItem Item { get; }
    public Guid Id => Item.Id;
    public string Name => Item.Name;
    public string Remark => Item.Remark;
    public bool HasRemark => Item.Remark.Length > 0;

    /// <summary>Two-way bound to the checkbox; the change is pushed to the service.</summary>
    public bool IsBought
    {
        get => Item.IsBought;
        set
        {
            if (Item.IsBought == value) return;
            _onBoughtChanged(this, value);
            Raise();
        }
    }

    public void Refresh()
    {
        Raise(nameof(Name));
        Raise(nameof(Remark));
        Raise(nameof(HasRemark));
        Raise(nameof(IsBought));
    }
}
