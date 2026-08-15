using ShoppingMaui.ViewModels;

namespace ShoppingMaui.Views;

public partial class CategoryProductsPage : ContentPage
{
    public CategoryProductsPage()
        : this(IPlatformApplication.Current!.Services.GetRequiredService<CategoryProductsViewModel>())
    {
    }

    public CategoryProductsPage(CategoryProductsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
