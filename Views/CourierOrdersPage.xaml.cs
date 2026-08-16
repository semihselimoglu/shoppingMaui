using ShoppingMaui.ViewModels;

namespace ShoppingMaui.Views;

public partial class CourierOrdersPage : ContentPage
{
    public CourierOrdersPage()
        : this(IPlatformApplication.Current!.Services.GetRequiredService<CourierOrdersViewModel>())
    {
    }

    public CourierOrdersPage(CourierOrdersViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is CourierOrdersViewModel viewModel)
            viewModel.Reload();
    }
}
