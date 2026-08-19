using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShoppingMaui.Services;

namespace ShoppingMaui.ViewModels;

public partial class ProfileEditViewModel : ObservableObject
{
    private readonly AuthService _auth;

    [ObservableProperty]
    public partial string FullName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Phone { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ErrorText { get; set; } = string.Empty;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorText);

    public ProfileEditViewModel(AuthService auth)
    {
        _auth = auth;
        FullName = _auth.FullName;
        Phone = _auth.Phone;
    }

    public void Reload()
    {
        FullName = _auth.FullName;
        Phone = _auth.Phone;
        ErrorText = string.Empty;
    }

    [RelayCommand]
    private static Task GoBack() => Shell.Current.GoToAsync("..");

    [RelayCommand]
    private async Task Save()
    {
        ErrorText = string.Empty;
        var result = await Task.Run(() =>
        {
            var ok = _auth.TryUpdateProfile(FullName, Phone, out var error);
            return (ok, error);
        });
        if (!result.ok)
        {
            ErrorText = result.error;
            return;
        }

        await Shell.Current.GoToAsync("..");
    }

    partial void OnErrorTextChanged(string value) => OnPropertyChanged(nameof(HasError));
}
