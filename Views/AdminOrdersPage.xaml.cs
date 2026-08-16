using ShoppingMaui.ViewModels;

namespace ShoppingMaui.Views;

public partial class AdminOrdersPage : ContentPage
{
    public AdminOrdersPage()
        : this(IPlatformApplication.Current!.Services.GetRequiredService<AdminOrdersViewModel>())
    {
    }

    public AdminOrdersPage(AdminOrdersViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is AdminOrdersViewModel viewModel)
            viewModel.Reload();
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        if (BindingContext is AdminOrdersViewModel viewModel)
            viewModel.AdaptToWidth(width);
    }
}
