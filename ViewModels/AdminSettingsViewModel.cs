using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShoppingMaui.Helpers;
using ShoppingMaui.Models;
using ShoppingMaui.Services;
using System.Collections.ObjectModel;

namespace ShoppingMaui.ViewModels;

public partial class AdminSettingsViewModel : ObservableObject
{
    private readonly StoreSettingsService _settings;
    private readonly AuthService _auth;
    private bool _wasWide = true;
    private bool _hasMeasuredWidth;

    [ObservableProperty]
    public partial bool IsSidebarExpanded { get; set; } = true;

    [ObservableProperty]
    public partial string DeliveryFeeText { get; set; } = "29";

    [ObservableProperty]
    public partial string MinCartText { get; set; } = "0";

    [ObservableProperty]
    public partial TimeSpan OpenTime { get; set; } = new(8, 0, 0);

    [ObservableProperty]
    public partial TimeSpan CloseTime { get; set; } = new(22, 0, 0);

    [ObservableProperty]
    public partial string StatusMessage { get; set; } = string.Empty;

    public double SidebarWidth => IsSidebarExpanded ? 260 : 72;
    public string SidebarToggleIcon => IsSidebarExpanded ? MaterialIcons.Menu : MaterialIcons.ChevronRight;
    public string Initials => _auth.Initials;
    public string AdminName => string.IsNullOrWhiteSpace(_auth.FullName) ? "Admin" : _auth.FullName;
    public string HoursPreview => $"{Format(OpenTime)} – {Format(CloseTime)}";
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);
    public ObservableCollection<AdminNavItem> NavItems { get; } = AdminNavigation.Items("settings");

    public AdminSettingsViewModel(StoreSettingsService settings, AuthService auth)
    {
        _settings = settings;
        _auth = auth;
        _auth.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(AuthService.FullName) or nameof(AuthService.IsLoggedIn) or null)
            {
                OnPropertyChanged(nameof(Initials));
                OnPropertyChanged(nameof(AdminName));
            }
        };
    }

    public void Reload() => _ = ReloadAsync();

    public async Task ReloadAsync()
    {
        await Task.Run(() => _settings.Reload());
        var current = _settings.Current;
        DeliveryFeeText = current.DeliveryFee.ToString("0.##");
        MinCartText = current.MinCartAmount.ToString("0.##");
        OpenTime = current.OpenTime;
        CloseTime = current.CloseTime;
        StatusMessage = string.Empty;
    }

    [RelayCommand]
    private void ToggleSidebar() => IsSidebarExpanded = !IsSidebarExpanded;

    public void AdaptToWidth(double width)
    {
        if (width <= 0)
            return;

        var isWide = width >= 960;
        if (!_hasMeasuredWidth)
        {
            _hasMeasuredWidth = true;
            _wasWide = isWide;
            if (!isWide)
                IsSidebarExpanded = false;
            return;
        }

        if (_wasWide && !isWide)
            IsSidebarExpanded = false;

        _wasWide = isWide;
    }

    [RelayCommand]
    private Task OpenNav(AdminNavItem? item)
    {
        if (item is null || item.IsActive)
            return Task.CompletedTask;

        return AdminNavigation.OpenAsync(item.Key);
    }

    [RelayCommand]
    private static Task ComingSoon(string? title) => AdminNavigation.ComingSoon(title);

    [RelayCommand]
    private async Task Logout()
    {
        var confirmed = await Shell.Current.DisplayAlert(
            "Çıkış Yap",
            "Yönetim panelinden çıkmak istiyor musunuz?",
            "Çıkış Yap",
            "Vazgeç");
        if (!confirmed)
            return;

        _auth.Logout();
        await Shell.Current.GoToAsync("//login");
    }

    [RelayCommand]
    private async Task Save()
    {
        if (!TryParseMoney(DeliveryFeeText, out var deliveryFee))
        {
            await Shell.Current.DisplayAlert("Ayarlar", "Geçerli bir teslimat ücreti yazın.", "Tamam");
            return;
        }

        if (!TryParseMoney(MinCartText, out var minCart))
        {
            await Shell.Current.DisplayAlert("Ayarlar", "Geçerli bir minimum sepet tutarı yazın.", "Tamam");
            return;
        }

        if (!_settings.TrySave(deliveryFee, minCart, OpenTime, CloseTime, out var error))
        {
            await Shell.Current.DisplayAlert("Ayarlar", error, "Tamam");
            return;
        }

        StatusMessage = "Ayarlar kaydedildi.";
        Reload();
        StatusMessage = "Ayarlar kaydedildi.";
    }

    partial void OnIsSidebarExpandedChanged(bool value)
    {
        OnPropertyChanged(nameof(SidebarWidth));
        OnPropertyChanged(nameof(SidebarToggleIcon));
    }

    partial void OnOpenTimeChanged(TimeSpan value) => OnPropertyChanged(nameof(HoursPreview));
    partial void OnCloseTimeChanged(TimeSpan value) => OnPropertyChanged(nameof(HoursPreview));
    partial void OnStatusMessageChanged(string value) => OnPropertyChanged(nameof(HasStatusMessage));

    private static bool TryParseMoney(string value, out decimal amount)
    {
        var text = value.Trim().Replace(',', '.');
        return decimal.TryParse(text, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out amount);
    }

    private static string Format(TimeSpan value)
    {
        var minutes = Math.Clamp((int)Math.Round(value.TotalMinutes), 0, 24 * 60 - 1);
        return $"{minutes / 60:00}:{minutes % 60:00}";
    }
}
