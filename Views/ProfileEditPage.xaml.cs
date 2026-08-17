using ShoppingMaui.ViewModels;

namespace ShoppingMaui.Views;

public partial class ProfileEditPage : ContentPage
{
    public ProfileEditPage()
        : this(IPlatformApplication.Current!.Services.GetRequiredService<ProfileEditViewModel>())
    {
    }

    public ProfileEditPage(ProfileEditViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is ProfileEditViewModel viewModel)
            viewModel.Reload();
    }
}
