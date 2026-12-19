using ShoppingMaui.ViewModels;

namespace ShoppingMaui.Views;

public partial class AdminDashboardPage : ContentPage
{
    public AdminDashboardPage()
        : this(IPlatformApplication.Current!.Services.GetRequiredService<AdminDashboardViewModel>())
    {
    }

    public AdminDashboardPage(AdminDashboardViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is AdminDashboardViewModel viewModel)
            viewModel.Reload();
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        if (BindingContext is AdminDashboardViewModel viewModel)
            viewModel.AdaptToWidth(width);
    }
}
