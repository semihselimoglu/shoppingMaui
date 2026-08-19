using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShoppingMaui.Services;

namespace ShoppingMaui.ViewModels;

public partial class LoginViewModel : ObservableObject
{
    private readonly AuthService _auth;

    [ObservableProperty]
    public partial string Username { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Password { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool RememberMe { get; set; }

    [ObservableProperty]
    public partial bool IsPasswordHidden { get; set; } = true;

    [ObservableProperty]
    public partial bool HasError { get; set; }

    [ObservableProperty]
    public partial string ErrorMessage { get; set; } = "Telefon veya şifre hatalı. Lütfen tekrar deneyin.";

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    public string PasswordToggleIcon => IsPasswordHidden
        ? Helpers.MaterialIcons.Visibility
        : Helpers.MaterialIcons.VisibilityOff;

    public LoginViewModel(AuthService auth)
    {
        _auth = auth;
    }

    [RelayCommand]
    private void ToggleRemember() => RememberMe = !RememberMe;

    [RelayCommand]
    private void TogglePassword() => IsPasswordHidden = !IsPasswordHidden;

    [RelayCommand]
    private async Task Login()
    {
        if (IsBusy)
            return;

        HasError = false;

        if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
        {
            ShowError("Telefon veya e-posta ve şifre gerekli.");
            return;
        }

        IsBusy = true;
        var ok = await Task.Run(() => _auth.TryLogin(Username, Password, RememberMe));
        IsBusy = false;

        if (!ok)
        {
            ShowError(string.IsNullOrWhiteSpace(_auth.LastError)
                ? "Telefon veya şifre hatalı. Lütfen tekrar deneyin."
                : _auth.LastError);
            return;
        }

        await Shell.Current.GoToAsync(_auth.LoggedInRoute);
    }

    [RelayCommand]
    private static Task ForgotPassword() =>
        Shell.Current.DisplayAlert("Şifremi unuttum", "Bu özellik sonraki adımda eklenecek.", "Tamam");

    [RelayCommand]
    private static Task Google() =>
        Shell.Current.DisplayAlert("Google", "Google ile giriş sonraki adımda eklenecek.", "Tamam");

    [RelayCommand]
    private static Task Register() => Shell.Current.GoToAsync("//register");

    private void ShowError(string message)
    {
        ErrorMessage = message;
        HasError = true;
    }

    partial void OnUsernameChanged(string value) => HasError = false;
    partial void OnPasswordChanged(string value) => HasError = false;
    partial void OnIsPasswordHiddenChanged(bool value) => OnPropertyChanged(nameof(PasswordToggleIcon));
}
