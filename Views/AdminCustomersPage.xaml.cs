using ShoppingMaui.ViewModels;

namespace ShoppingMaui.Views;

public partial class AdminCustomersPage : ContentPage
{
    public AdminCustomersPage()
        : this(IPlatformApplication.Current!.Services.GetRequiredService<AdminCustomersViewModel>())
    {
    }

    public AdminCustomersPage(AdminCustomersViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is AdminCustomersViewModel viewModel)
            viewModel.Reload();
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        if (BindingContext is AdminCustomersViewModel viewModel)
            viewModel.AdaptToWidth(width);
    }
}
