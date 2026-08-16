using ShoppingMaui.ViewModels;

namespace ShoppingMaui.Views;

public partial class AdminCouriersPage : ContentPage
{
    public AdminCouriersPage()
        : this(IPlatformApplication.Current!.Services.GetRequiredService<AdminCouriersViewModel>())
    {
    }

    public AdminCouriersPage(AdminCouriersViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is AdminCouriersViewModel viewModel)
            viewModel.Reload();
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        if (BindingContext is AdminCouriersViewModel viewModel)
            viewModel.AdaptToWidth(width);
    }
}
