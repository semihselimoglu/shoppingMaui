using ShoppingMaui.ViewModels;

namespace ShoppingMaui.Views;

public partial class CartPage : ContentPage
{
    public CartPage()
        : this(IPlatformApplication.Current!.Services.GetRequiredService<CartViewModel>())
    {
    }

    public CartPage(CartViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is CartViewModel viewModel)
            await viewModel.ReloadAsync();
    }
}
