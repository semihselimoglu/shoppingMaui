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
}
