using ShoppingMaui.ViewModels;

namespace ShoppingMaui.Views;

public partial class AdminStockPage : ContentPage
{
    public AdminStockPage()
        : this(IPlatformApplication.Current!.Services.GetRequiredService<AdminStockViewModel>())
    {
    }

    public AdminStockPage(AdminStockViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is AdminStockViewModel viewModel)
            viewModel.Reload();
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        if (BindingContext is AdminStockViewModel viewModel)
            viewModel.AdaptToWidth(width);
    }
}
