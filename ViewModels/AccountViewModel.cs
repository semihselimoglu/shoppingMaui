using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShoppingMaui.Helpers;
using ShoppingMaui.Models;
using ShoppingMaui.Services;

namespace ShoppingMaui.ViewModels;

public partial class AccountViewModel : ObservableObject
{
    private readonly AuthService _auth;

    public string Initials => _auth.Initials;
    public string FullName => _auth.FullName;
    public string Phone => _auth.Phone;
    public string AppVersion { get; } = $"v{AppInfo.Current.VersionString} (Build {AppInfo.Current.BuildString})";

    public ObservableCollection<AccountMenuItem> MenuItems { get; } =
    [
        new() { Key = "profile", Title = "Profili Düzenle", Icon = MaterialIcons.Edit },
        new() { Key = "addresses", Title = "Adreslerim", Icon = MaterialIcons.LocationOn },
        new() { Key = "payments", Title = "Ödeme Yöntemlerim", Icon = MaterialIcons.CreditCard },
        new() { Key = "notifications", Title = "Bildirimler", Icon = MaterialIcons.Notifications },
        new() { Key = "help", Title = "Yardım / Destek", Icon = MaterialIcons.Help },
        new() { Key = "settings", Title = "Sipariş Ayarları", Icon = MaterialIcons.Settings },
        new()
        {
            Key = "logout",
            Title = "Çıkış Yap",
            Icon = MaterialIcons.Logout,
            IsDestructive = true,
            ShowDivider = false
        }
    ];

    public AccountViewModel(AuthService auth)
    {
        _auth = auth;
        _auth.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(AuthService.FullName) or nameof(AuthService.Phone) or nameof(AuthService.IsLoggedIn) or null)
            {
                OnPropertyChanged(nameof(Initials));
                OnPropertyChanged(nameof(FullName));
                OnPropertyChanged(nameof(Phone));
            }
        };
    }

    [RelayCommand]
    private static Task OpenProfile() => Shell.Current.GoToAsync("profile");

    [RelayCommand]
    private async Task OpenItem(AccountMenuItem? item)
    {
        if (item is null)
            return;

        if (item.IsDestructive)
        {
            var confirmed = await Shell.Current.DisplayAlert(
                "Çıkış Yap",
                "Hesabınızdan çıkmak istiyor musunuz?",
                "Çıkış Yap",
                "Vazgeç");

            if (!confirmed)
                return;

            _auth.Logout();
            await Shell.Current.GoToAsync("//login");
            return;
        }

        if (item.Key == "addresses")
        {
            await Shell.Current.GoToAsync("addresses");
            return;
        }

        if (item.Key == "profile")
        {
            await Shell.Current.GoToAsync("profile");
            return;
        }

        if (item.Key == "notifications")
        {
            await Shell.Current.GoToAsync("notifications");
            return;
        }

        await Shell.Current.DisplayAlert(item.Title, "Bu ekran sonraki adımda eklenecek.", "Tamam");
    }
}
