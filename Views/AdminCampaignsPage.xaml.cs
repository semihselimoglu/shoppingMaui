using ShoppingMaui.ViewModels;

namespace ShoppingMaui.Views;

public partial class AdminCampaignsPage : ContentPage
{
    public AdminCampaignsPage()
        : this(IPlatformApplication.Current!.Services.GetRequiredService<AdminCampaignsViewModel>())
    {
    }

    public AdminCampaignsPage(AdminCampaignsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is AdminCampaignsViewModel viewModel)
            viewModel.Reload();
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        if (BindingContext is AdminCampaignsViewModel viewModel)
            viewModel.AdaptToWidth(width);
    }
}
