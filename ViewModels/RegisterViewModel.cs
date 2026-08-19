using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShoppingMaui.Services;

namespace ShoppingMaui.ViewModels;

public partial class RegisterViewModel : ObservableObject
{
    private readonly AuthService _auth;

    [ObservableProperty]
    public partial string FullName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Phone { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Email { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Password { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PasswordConfirm { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsPasswordHidden { get; set; } = true;

    [ObservableProperty]
    public partial bool HasError { get; set; }

    [ObservableProperty]
    public partial string ErrorMessage { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    public string PasswordToggleIcon => IsPasswordHidden
        ? Helpers.MaterialIcons.Visibility
        : Helpers.MaterialIcons.VisibilityOff;

    public RegisterViewModel(AuthService auth)
    {
        _auth = auth;
    }

    [RelayCommand]
    private void TogglePassword() => IsPasswordHidden = !IsPasswordHidden;

    [RelayCommand]
    private static Task GoToLogin() => Shell.Current.GoToAsync("//login");

    [RelayCommand]
    private async Task Register()
    {
        if (IsBusy)
            return;

        HasError = false;
        ErrorMessage = string.Empty;

        if (Password != PasswordConfirm)
        {
            ShowError("Şifreler eşleşmiyor.");
            return;
        }

        IsBusy = true;
        var result = await Task.Run(() =>
        {
            var ok = _auth.TryRegister(FullName, Phone, Email, Password, out var error);
            return (ok, error);
        });
        IsBusy = false;

        if (!result.ok)
        {
            ShowError(result.error);
            return;
        }

        await Shell.Current.GoToAsync("//home");
    }

    private void ShowError(string message)
    {
        ErrorMessage = message;
        HasError = true;
    }

    partial void OnFullNameChanged(string value) => HasError = false;
    partial void OnPhoneChanged(string value) => HasError = false;
    partial void OnEmailChanged(string value) => HasError = false;
    partial void OnPasswordChanged(string value) => HasError = false;
    partial void OnPasswordConfirmChanged(string value) => HasError = false;
    partial void OnIsPasswordHiddenChanged(bool value) => OnPropertyChanged(nameof(PasswordToggleIcon));
}
