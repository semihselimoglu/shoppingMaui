using ShoppingMaui.ViewModels;

namespace ShoppingMaui.Views;

public partial class AdminCategoriesPage : ContentPage
{
    public AdminCategoriesPage()
        : this(IPlatformApplication.Current!.Services.GetRequiredService<AdminCategoriesViewModel>())
    {
    }

    public AdminCategoriesPage(AdminCategoriesViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is AdminCategoriesViewModel viewModel)
            viewModel.Reload();
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        if (BindingContext is AdminCategoriesViewModel viewModel)
            viewModel.AdaptToWidth(width);
    }
}
