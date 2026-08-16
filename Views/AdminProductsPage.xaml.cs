using ShoppingMaui.ViewModels;

namespace ShoppingMaui.Views;

public partial class AdminProductsPage : ContentPage
{
    public AdminProductsPage()
        : this(IPlatformApplication.Current!.Services.GetRequiredService<AdminProductsViewModel>())
    {
    }

    public AdminProductsPage(AdminProductsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is AdminProductsViewModel viewModel)
            viewModel.Reload();
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        if (BindingContext is AdminProductsViewModel viewModel)
            viewModel.AdaptToWidth(width);
    }
}
