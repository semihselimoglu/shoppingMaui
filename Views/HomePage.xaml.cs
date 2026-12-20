using ShoppingMaui.ViewModels;

namespace ShoppingMaui.Views;

public partial class HomePage : ContentPage
{
    public HomePage()
        : this(IPlatformApplication.Current!.Services.GetRequiredService<HomeViewModel>())
    {
    }

    public HomePage(HomeViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is HomeViewModel viewModel)
            await viewModel.EnsureLoadedAsync();
    }

    private void OnSearchCompleted(object? sender, EventArgs e)
    {
        if (BindingContext is HomeViewModel viewModel)
            viewModel.SearchCommand.Execute(null);
    }
}
