using ShoppingMaui.ViewModels;

namespace ShoppingMaui.Views;

public partial class AdminSettingsPage : ContentPage
{
    public AdminSettingsPage()
        : this(IPlatformApplication.Current!.Services.GetRequiredService<AdminSettingsViewModel>())
    {
    }

    public AdminSettingsPage(AdminSettingsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is AdminSettingsViewModel viewModel)
            viewModel.Reload();
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        if (BindingContext is AdminSettingsViewModel viewModel)
            viewModel.AdaptToWidth(width);
    }
}
