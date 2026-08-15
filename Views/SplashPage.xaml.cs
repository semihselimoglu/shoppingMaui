using ShoppingMaui.ViewModels;

namespace ShoppingMaui.Views;

public partial class SplashPage : ContentPage
{
    public SplashPage()
        : this(IPlatformApplication.Current!.Services.GetRequiredService<SplashViewModel>())
    {
    }

    public SplashPage(SplashViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is SplashViewModel viewModel)
            await viewModel.StartAsync();
    }

    protected override bool OnBackButtonPressed() => true;
}
