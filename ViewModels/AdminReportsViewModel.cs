using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShoppingMaui.Helpers;
using ShoppingMaui.Models;
using ShoppingMaui.Services;

namespace ShoppingMaui.ViewModels;

public partial class AdminReportsViewModel : ObservableObject
{
    private readonly AdminAnalyticsService _analytics;
    private readonly AuthService _auth;
    private int _days = 30;

    [ObservableProperty]
    public partial bool IsSidebarExpanded { get; set; } = true;

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    [ObservableProperty]
    public partial string RevenueText { get; set; } = "₺0,00";

    [ObservableProperty]
    public partial string AverageOrderText { get; set; } = "₺0,00";

    [ObservableProperty]
    public partial int OrderCount { get; set; }

    [ObservableProperty]
    public partial int DeliveredCount { get; set; }

    [ObservableProperty]
    public partial int CancelledCount { get; set; }

    [ObservableProperty]
    public partial int FailedCount { get; set; }

    public double SidebarWidth => IsSidebarExpanded ? 240 : 68;
    public string SidebarToggleIcon => IsSidebarExpanded ? MaterialIcons.MenuOpen : MaterialIcons.Menu;
    public bool HasTopProducts => TopProducts.Count > 0;

    public ObservableCollection<AdminNavItem> NavItems { get; } = AdminNavigation.Items("reports");
    public ObservableCollection<AdminFilterChip> Ranges { get; } =
    [
        new() { Key = "7", Title = "Son 7 Gün" },
        new() { Key = "30", Title = "Son 30 Gün", IsSelected = true },
        new() { Key = "90", Title = "Son 90 Gün" }
    ];
    public ObservableCollection<AdminTopProduct> TopProducts { get; } = [];

    public AdminReportsViewModel(AdminAnalyticsService analytics, AuthService auth)
    {
        _analytics = analytics;
        _auth = auth;
    }

    public void AdaptToWidth(double width)
    {
        if (width <= 0)
            return;
        IsSidebarExpanded = width >= 960;
    }

    public void Reload() => _ = RefreshAsync();

    [RelayCommand]
    private async Task SelectRange(AdminFilterChip? chip)
    {
        if (chip is null || !int.TryParse(chip.Key, out var days))
            return;

        _days = days;
        foreach (var item in Ranges)
            item.IsSelected = item.Key == chip.Key;

        await RefreshAsync();
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        IsRefreshing = true;
        try
        {
            var report = await Task.Run(() => _analytics.GetReport(_days));
            RevenueText = $"₺{report.Revenue:N2}";
            AverageOrderText = $"₺{report.AverageOrderValue:N2}";
            OrderCount = report.OrderCount;
            DeliveredCount = report.DeliveredCount;
            CancelledCount = report.CancelledCount;
            FailedCount = report.FailedCount;

            TopProducts.Clear();
            foreach (var product in report.TopProducts)
                TopProducts.Add(product);

            OnPropertyChanged(nameof(HasTopProducts));
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    [RelayCommand]
    private void ToggleSidebar() => IsSidebarExpanded = !IsSidebarExpanded;

    [RelayCommand]
    private static Task OpenNav(AdminNavItem? item) => AdminNavigation.OpenAsync(item?.Key);

    [RelayCommand]
    private static Task OpenSettings() => AdminNavigation.OpenAsync("settings");

    [RelayCommand]
    private async Task Logout()
    {
        var confirmed = await Shell.Current.DisplayAlert("Çıkış Yap", "Admin panelinden çıkmak istiyor musunuz?", "Çıkış Yap", "Vazgeç");
        if (!confirmed)
            return;
        _auth.Logout();
        await Shell.Current.GoToAsync("//login");
    }

    partial void OnIsSidebarExpandedChanged(bool value)
    {
        OnPropertyChanged(nameof(SidebarWidth));
        OnPropertyChanged(nameof(SidebarToggleIcon));
    }
}
