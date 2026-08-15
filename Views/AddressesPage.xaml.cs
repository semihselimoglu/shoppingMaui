using ShoppingMaui.ViewModels;

namespace ShoppingMaui.Views;

public partial class AddressesPage : ContentPage
{
    public AddressesPage()
        : this(IPlatformApplication.Current!.Services.GetRequiredService<AddressesViewModel>())
    {
    }

    public AddressesPage(AddressesViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
