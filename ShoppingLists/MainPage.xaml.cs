using ShoppingLists.ViewModels;

namespace ShoppingLists
{
    public partial class MainPage : ContentPage
    {
        private readonly MainViewModel _viewModel;

        public MainPage(MainViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            BindingContext = viewModel;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await _viewModel.InitializeAsync();
        }

        private void OnNameCompleted(object? sender, EventArgs e) => RemarkEntry.Focus();

        private void OnReorderCompleted(object? sender, EventArgs e) => _viewModel.OnReordered();
    }
}
