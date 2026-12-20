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

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is OrdersViewModel viewModel)
            await viewModel.RefreshOrdersCommand.ExecuteAsync(null);
    }
}
