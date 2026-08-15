using ShoppingMaui.ViewModels;

namespace ShoppingMaui.Views;

public partial class OrderDetailPage : ContentPage
{
    public OrderDetailPage()
        : this(IPlatformApplication.Current!.Services.GetRequiredService<OrderDetailViewModel>())
    {
    }

    public OrderDetailPage(OrderDetailViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
