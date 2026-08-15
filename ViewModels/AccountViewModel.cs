using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShoppingMaui.Helpers;
using ShoppingMaui.Models;

namespace ShoppingMaui.ViewModels;

public partial class AccountViewModel : ObservableObject
{
    public string Initials { get; } = "AY";
    public string FullName { get; } = "Ahmet Yılmaz";
    public string Phone { get; } = "+90 532 123 45 67";
    public string AppVersion { get; } = "v1.2.4 (Build 402)";

    public ObservableCollection<AccountMenuItem> MenuItems { get; } =
    [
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

            if (confirmed)
                await Shell.Current.DisplayAlert("Çıkış", "Giriş ekranı sonraki adımda eklenecek.", "Tamam");

            return;
        }

        await Shell.Current.DisplayAlert(item.Title, "Bu ekran sonraki adımda eklenecek.", "Tamam");
    }
}
