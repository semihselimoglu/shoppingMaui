using ShoppingMaui.ViewModels;

namespace ShoppingMaui.Views;

public partial class FavoritesPage : ContentPage
{
    public FavoritesPage()
        : this(IPlatformApplication.Current!.Services.GetRequiredService<FavoritesViewModel>())
    {
    }

    public FavoritesPage(FavoritesViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
