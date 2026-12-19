using ShoppingMaui.ViewModels;

namespace ShoppingMaui.Views;

public partial class AdminReportsPage : ContentPage
{
    public AdminReportsPage()
        : this(IPlatformApplication.Current!.Services.GetRequiredService<AdminReportsViewModel>())
    {
    }

    public AdminReportsPage(AdminReportsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is AdminReportsViewModel viewModel)
            viewModel.Reload();
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        if (BindingContext is AdminReportsViewModel viewModel)
            viewModel.AdaptToWidth(width);
    }
}
