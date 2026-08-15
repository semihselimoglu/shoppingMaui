using ShoppingMaui.ViewModels;

namespace ShoppingMaui.Views;

public partial class RegisterPage : ContentPage
{
    public RegisterPage()
        : this(IPlatformApplication.Current!.Services.GetRequiredService<RegisterViewModel>())
    {
    }

    public RegisterPage(RegisterViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override bool OnBackButtonPressed()
    {
        if (BindingContext is RegisterViewModel viewModel)
            viewModel.GoToLoginCommand.Execute(null);

        return true;
    }
}
