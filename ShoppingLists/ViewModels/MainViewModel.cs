using System.Collections.ObjectModel;
using System.Windows.Input;
using ShoppingLists.Core;

namespace ShoppingLists.ViewModels;

public class MainViewModel : ObservableObject
{
    private readonly ShoppingListService _service;
    private bool _loaded;
    private string _nameInput = "";
    private string _remarkInput = "";
    private ItemViewModel? _editing;
    private string? _pickedName;

    public MainViewModel(ShoppingListService service)
    {
        _service = service;
        SubmitCommand = new Command(Submit, () => NameKey.Clean(NameInput).Length > 0);
        CancelEditCommand = new Command(CancelEdit);
        PickCommand = new Command<string>(Pick);
        EditCommand = new Command<ItemViewModel>(BeginEdit);
        DeleteCommand = new Command<ItemViewModel>(Delete);
        OpenListCommand = new Command<ListSummaryViewModel>(OpenList);
    }

    /// <summary>Items of the open list.</summary>
    public ObservableCollection<ItemViewModel> Items { get; } = new();
    public ObservableCollection<string> Suggestions { get; } = new();
    public ObservableCollection<string> Completions { get; } = new();

    /// <summary>Collapsed headers of every list except the open one, in the saved order.</summary>
    public ObservableCollection<ListSummaryViewModel> OtherLists { get; } = new();

    public ICommand SubmitCommand { get; }
    public ICommand CancelEditCommand { get; }
    public ICommand PickCommand { get; }
    public ICommand EditCommand { get; }
    public ICommand DeleteCommand { get; }
    public ICommand OpenListCommand { get; }

    public string NameInput
    {
        get => _nameInput;
        set
        {
            if (!Set(ref _nameInput, value ?? "")) return;
            if (_pickedName is not null && _pickedName != _nameInput) _pickedName = null;
            RefreshCompletions();
            RefreshVisibility();
            ((Command)SubmitCommand).ChangeCanExecute();
        }
    }

    public string RemarkInput
    {
        get => _remarkInput;
        set => Set(ref _remarkInput, value ?? "");
    }

    public bool IsEditing => _editing is not null;
    public string SubmitText => IsEditing ? "Save" : "Add";

    // ---- Open list header ----

    public string CurrentListName => _service.Current.Name;
    public string CurrentSummary => Summarize(_service.Current);
    public bool TrackHistory => _service.Current.TrackHistory;
    public bool CanDeleteCurrent => _service.Lists.Count > 1;
    public bool CanMoveCurrentUp => _service.Lists[0] != _service.Current;
    public bool CanMoveCurrentDown => _service.Lists[^1] != _service.Current;
    public bool HasTicked => _service.Current.TickedCount > 0;

    public static string Summarize(ItemList list) => $"{list.TickedCount}/{list.Items.Count}";

    /// <summary>Likely items, shown as chips while the name box is empty.</summary>
    public bool ShowSuggestions => NameKey.Clean(NameInput).Length == 0 && Suggestions.Count > 0;

    /// <summary>Substring matches of earlier names, shown while typing (hidden right after a pick).</summary>
    public bool ShowCompletions => Completions.Count > 0 && _pickedName is null;

    public async Task InitializeAsync()
    {
        if (_loaded) return;
        _loaded = true;
        await _service.LoadAsync();
        LoadCurrentList();
    }

    // ---- List management (prompts are shown by the page) ----

    public void AddList(string? name)
    {
        if (_service.AddList(name) is null) return;
        LoadCurrentList();
        Save();
    }

    public void RenameCurrent(string? name)
    {
        if (!_service.RenameList(_service.Current.Id, name)) return;
        RefreshListInfo();
        Save();
    }

    public void DuplicateCurrent()
    {
        if (_service.DuplicateList(_service.Current.Id) is null) return;
        LoadCurrentList();
        Save();
    }

    public void DeleteCurrent()
    {
        if (!_service.DeleteList(_service.Current.Id)) return;
        LoadCurrentList();
        Save();
    }

    public void MoveCurrent(int delta)
    {
        if (!_service.MoveList(_service.Current.Id, delta)) return;
        RefreshListInfo();
        Save();
    }

    public void SetTrackHistory(bool track)
    {
        if (!_service.SetTrackHistory(_service.Current.Id, track)) return;
        RefreshSuggestions();
        RefreshListInfo();
        Save();
    }

    public void ClearTicked()
    {
        if (_service.ClearTicked() == 0) return;
        if (_editing is not null && !_service.Items.Contains(_editing.Item)) CancelEdit();
        foreach (var vm in Items.Where(i => i.IsBought).ToList()) Items.Remove(vm);
        RefreshSuggestions();
        RefreshListInfo();
        Save();
    }

    public void ResetList()
    {
        if (_service.ResetList() == 0) return;
        foreach (var vm in Items) vm.Refresh();
        RefreshListInfo();
        Save();
    }

    private void OpenList(ListSummaryViewModel? list)
    {
        if (list is null || !_service.SelectList(list.Id)) return;
        LoadCurrentList();
        Save();
    }

    /// <summary>Rebuilds everything shown for the open list (after switching, adding or deleting lists).</summary>
    private void LoadCurrentList()
    {
        _editing = null;
        _pickedName = null;
        NameInput = "";
        RemarkInput = "";
        RaiseEditingChanged();

        Items.Clear();
        foreach (var item in _service.Items) Items.Add(Wrap(item));
        RefreshSuggestions();
        RefreshListInfo();
    }

    private void RefreshListInfo()
    {
        var current = _service.Current;
        OtherLists.Clear();
        foreach (var list in _service.Lists)
            if (list != current) OtherLists.Add(new ListSummaryViewModel(list));

        Raise(nameof(CurrentListName));
        Raise(nameof(CurrentSummary));
        Raise(nameof(TrackHistory));
        Raise(nameof(CanDeleteCurrent));
        Raise(nameof(CanMoveCurrentUp));
        Raise(nameof(CanMoveCurrentDown));
        Raise(nameof(HasTicked));
    }

    // ---- Items ----

    private void Submit()
    {
        if (_editing is null)
        {
            var item = _service.AddItem(NameInput, RemarkInput);
            if (item is null) return;
            Items.Insert(FirstBoughtIndex(), Wrap(item));
            PersistOrder();
        }
        else
        {
            if (!_service.UpdateItem(_editing.Id, NameInput, RemarkInput)) return;
            _editing.Refresh();
            _editing = null;
        }

        NameInput = "";
        RemarkInput = "";
        RaiseEditingChanged();
        RefreshSuggestions();
        RefreshListInfo();
        Save();
    }

    private void BeginEdit(ItemViewModel? item)
    {
        if (item is null || item.IsBought) return;
        _editing = item;
        _pickedName = item.Name;          // don't pop completions for the unchanged name
        NameInput = item.Name;
        RemarkInput = item.Remark;
        RaiseEditingChanged();
    }

    private void CancelEdit()
    {
        _editing = null;
        NameInput = "";
        RemarkInput = "";
        RaiseEditingChanged();
    }

    private void Pick(string? name)
    {
        if (string.IsNullOrEmpty(name)) return;
        _pickedName = name;
        NameInput = name;
    }

    private void Delete(ItemViewModel? item)
    {
        if (item is null) return;
        if (_editing == item) CancelEdit();
        _service.DeleteItem(item.Id);
        Items.Remove(item);
        RefreshSuggestions();
        RefreshListInfo();
        Save();
    }

    private void OnBoughtChanged(ItemViewModel item, bool bought)
    {
        if (_editing == item) CancelEdit();
        _service.SetBought(item.Id, bought);

        // Bought items sink to the very bottom; unticked ones surface to the very top.
        var from = Items.IndexOf(item);
        var to = bought ? Items.Count - 1 : 0;
        if (from >= 0 && from != to) Items.Move(from, to);
        PersistOrder();

        RefreshSuggestions();
        Raise(nameof(CurrentSummary));
        Raise(nameof(HasTicked));
        Save();
    }

    /// <summary>Called by the page after a drag-and-drop reorder.</summary>
    public void OnReordered()
    {
        PersistOrder();
        Save();
    }

    private int FirstBoughtIndex()
    {
        for (var i = 0; i < Items.Count; i++)
            if (Items[i].IsBought) return i;
        return Items.Count;
    }

    private void PersistOrder() => _service.SetOrder(Items.Select(i => i.Id));

    private ItemViewModel Wrap(ShoppingItem item) => new(item, OnBoughtChanged);

    private void RefreshCompletions()
    {
        Completions.Clear();
        foreach (var name in _service.GetCompletions(NameInput)) Completions.Add(name);
    }

    private void RefreshSuggestions()
    {
        Suggestions.Clear();
        foreach (var name in _service.GetSuggestions()) Suggestions.Add(name);
        RefreshVisibility();
    }

    private void RefreshVisibility()
    {
        Raise(nameof(ShowSuggestions));
        Raise(nameof(ShowCompletions));
    }

    private void RaiseEditingChanged()
    {
        Raise(nameof(IsEditing));
        Raise(nameof(SubmitText));
    }

    private void Save()
    {
        _ = SaveAsync();

        async Task SaveAsync()
        {
            try { await _service.SaveAsync(); }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"Save failed: {ex}"); }
        }
    }
}
