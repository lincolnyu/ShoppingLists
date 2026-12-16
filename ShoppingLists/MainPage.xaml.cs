using ShoppingLists.ViewModels;

namespace ShoppingLists
{
    public partial class MainPage : ContentPage
    {
        /// <summary>The collapsed-lists panel never takes more than this share of the page height.</summary>
        private const double OtherListsMaxShare = 0.38;

        private readonly MainViewModel _viewModel;

        public MainPage(MainViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            BindingContext = viewModel;
            SizeChanged += (_, _) =>
            {
                if (Height > 0) OtherListsScroll.MaximumHeightRequest = Height * OtherListsMaxShare;
            };
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await _viewModel.InitializeAsync();
        }

        private void OnNameCompleted(object? sender, EventArgs e) => RemarkEntry.Focus();

        private void OnReorderCompleted(object? sender, EventArgs e) => _viewModel.OnReordered();

        private async void OnNewListClicked(object? sender, EventArgs e)
        {
            var name = await DisplayPromptAsync("New list", "Name of the list:", "Create", "Cancel", "e.g. Groceries, Packing");
            _viewModel.AddList(name);
        }

        private async void OnListMenuClicked(object? sender, EventArgs e)
        {
            const string rename = "Rename";
            const string duplicate = "Duplicate";
            const string moveUp = "Move up";
            const string moveDown = "Move down";
            const string clearTicked = "Clear ticked items";
            const string reset = "Untick all (reset)";
            const string historyOff = "Turn off history & suggestions";
            const string historyOn = "Turn on history & suggestions";
            const string delete = "Delete list";

            var actions = new List<string> { rename, duplicate };
            if (_viewModel.CanMoveCurrentUp) actions.Add(moveUp);
            if (_viewModel.CanMoveCurrentDown) actions.Add(moveDown);
            if (_viewModel.HasTicked) { actions.Add(clearTicked); actions.Add(reset); }
            actions.Add(_viewModel.TrackHistory ? historyOff : historyOn);

            var choice = await DisplayActionSheetAsync(_viewModel.CurrentListName, "Cancel",
                _viewModel.CanDeleteCurrent ? delete : null, actions.ToArray());

            switch (choice)
            {
                case rename:
                    var name = await DisplayPromptAsync("Rename list", "New name:", "Save", "Cancel",
                        initialValue: _viewModel.CurrentListName);
                    _viewModel.RenameCurrent(name);
                    break;
                case duplicate:
                    _viewModel.DuplicateCurrent();
                    break;
                case moveUp:
                    _viewModel.MoveCurrent(-1);
                    break;
                case moveDown:
                    _viewModel.MoveCurrent(1);
                    break;
                case clearTicked:
                    _viewModel.ClearTicked();
                    break;
                case reset:
                    _viewModel.ResetList();
                    break;
                case historyOff:
                    _viewModel.SetTrackHistory(false);
                    break;
                case historyOn:
                    _viewModel.SetTrackHistory(true);
                    break;
                case delete:
                    if (await DisplayAlertAsync("Delete list",
                            $"Delete \"{_viewModel.CurrentListName}\" and its items? This cannot be undone.",
                            "Delete", "Cancel"))
                        _viewModel.DeleteCurrent();
                    break;
            }
        }
    }
}
