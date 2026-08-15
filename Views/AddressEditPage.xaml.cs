using ShoppingMaui.ViewModels;

namespace ShoppingMaui.Views;

public partial class AddressEditPage : ContentPage
{
    public AddressEditPage()
        : this(IPlatformApplication.Current!.Services.GetRequiredService<AddressEditViewModel>())
    {
    }

    public AddressEditPage(AddressEditViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
