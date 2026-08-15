using ShoppingMaui.ViewModels;

namespace ShoppingMaui.Views;

public partial class AccountPage : ContentPage
{
    public AccountPage()
        : this(IPlatformApplication.Current!.Services.GetRequiredService<AccountViewModel>())
    {
    }

    public AccountPage(AccountViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
