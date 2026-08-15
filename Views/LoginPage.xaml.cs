using ShoppingMaui.ViewModels;

namespace ShoppingMaui.Views;

public partial class LoginPage : ContentPage
{
    public LoginPage()
        : this(IPlatformApplication.Current!.Services.GetRequiredService<LoginViewModel>())
    {
    }

    public LoginPage(LoginViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override bool OnBackButtonPressed() => true;
}
