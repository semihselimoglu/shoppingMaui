using ShoppingMaui.ViewModels;

namespace ShoppingMaui.Views;

public partial class ProductDetailPage : ContentPage
{
    public ProductDetailPage()
        : this(IPlatformApplication.Current!.Services.GetRequiredService<ProductDetailViewModel>())
    {
    }

    public ProductDetailPage(ProductDetailViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
