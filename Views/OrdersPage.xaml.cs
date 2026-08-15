using ShoppingMaui.ViewModels;

namespace ShoppingMaui.Views;

public partial class OrdersPage : ContentPage
{
    public OrdersPage()
        : this(IPlatformApplication.Current!.Services.GetRequiredService<OrdersViewModel>())
    {
    }

    public OrdersPage(OrdersViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
