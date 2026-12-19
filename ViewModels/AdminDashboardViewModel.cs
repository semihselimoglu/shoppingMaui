using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShoppingMaui.Helpers;
using ShoppingMaui.Models;
using ShoppingMaui.Services;

namespace ShoppingMaui.ViewModels;

public partial class AdminDashboardViewModel : ObservableObject
{
    private readonly AdminAnalyticsService _analytics;
    private readonly AuthService _auth;

    [ObservableProperty]
    public partial bool IsSidebarExpanded { get; set; } = true;

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    [ObservableProperty]
    public partial string TodayRevenueText { get; set; } = "₺0,00";

    [ObservableProperty]
    public partial string TotalRevenueText { get; set; } = "₺0,00";

    [ObservableProperty]
    public partial int TodayOrderCount { get; set; }

    [ObservableProperty]
    public partial int ActiveOrderCount { get; set; }

    [ObservableProperty]
    public partial int DeliveredOrderCount { get; set; }

    [ObservableProperty]
    public partial int CustomerCount { get; set; }

    [ObservableProperty]
    public partial int LowStockCount { get; set; }

    [ObservableProperty]
    public partial int OutOfStockCount { get; set; }

    [ObservableProperty]
    public partial int ActiveProductCount { get; set; }

    public double SidebarWidth => IsSidebarExpanded ? 240 : 68;
    public string SidebarToggleIcon => IsSidebarExpanded ? MaterialIcons.MenuOpen : MaterialIcons.Menu;
    public bool HasRecentOrders => RecentOrders.Count > 0;
    public bool HasLowStockProducts => LowStockProducts.Count > 0;

    public ObservableCollection<AdminNavItem> NavItems { get; } = AdminNavigation.Items("dashboard");
    public ObservableCollection<AdminRecentOrderItem> RecentOrders { get; } = [];
    public ObservableCollection<Product> LowStockProducts { get; } = [];

    public AdminDashboardViewModel(AdminAnalyticsService analytics, AuthService auth)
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
    private async Task RefreshAsync()
    {
        IsRefreshing = true;
        try
        {
            var data = await Task.Run(() => _analytics.GetDashboard());
            TodayRevenueText = $"₺{data.TodayRevenue:N2}";
            TotalRevenueText = $"₺{data.TotalRevenue:N2}";
            TodayOrderCount = data.TodayOrderCount;
            ActiveOrderCount = data.ActiveOrderCount;
            DeliveredOrderCount = data.DeliveredOrderCount;
            CustomerCount = data.CustomerCount;
            LowStockCount = data.LowStockCount;
            OutOfStockCount = data.OutOfStockCount;
            ActiveProductCount = data.ActiveProductCount;

            RecentOrders.Clear();
            foreach (var order in data.RecentOrders)
                RecentOrders.Add(order);

            LowStockProducts.Clear();
            foreach (var product in data.LowStockProducts)
                LowStockProducts.Add(product);

            OnPropertyChanged(nameof(HasRecentOrders));
            OnPropertyChanged(nameof(HasLowStockProducts));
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
    private static Task OpenOrders() => AdminNavigation.OpenAsync("orders");

    [RelayCommand]
    private static Task OpenStock() => AdminNavigation.OpenAsync("stock");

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
