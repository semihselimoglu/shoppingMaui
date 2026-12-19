using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShoppingMaui.Helpers;
using ShoppingMaui.Models;
using ShoppingMaui.Services;

namespace ShoppingMaui.ViewModels;

public partial class AdminStockViewModel : ObservableObject
{
    private readonly ICatalogService _catalog;
    private readonly AdminAnalyticsService _analytics;
    private readonly AuthService _auth;
    private List<Product> _all = [];
    private string _filterKey = "low";

    [ObservableProperty]
    public partial bool IsSidebarExpanded { get; set; } = true;

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    public double SidebarWidth => IsSidebarExpanded ? 240 : 68;
    public string SidebarToggleIcon => IsSidebarExpanded ? MaterialIcons.MenuOpen : MaterialIcons.Menu;
    public bool IsEmpty => VisibleProducts.Count == 0;

    public ObservableCollection<AdminNavItem> NavItems { get; } = AdminNavigation.Items("stock");
    public ObservableCollection<AdminFilterChip> Filters { get; } =
    [
        new() { Key = "low", Title = "Kritik (≤5)", IsSelected = true },
        new() { Key = "out", Title = "Tükenen" },
        new() { Key = "all", Title = "Tümü" }
    ];
    public ObservableCollection<Product> VisibleProducts { get; } = [];

    public AdminStockViewModel(ICatalogService catalog, AdminAnalyticsService analytics, AuthService auth)
    {
        _catalog = catalog;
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
            _all = (await Task.Run(() => _catalog.GetAllProducts()))
                .OrderBy(item => item.Stock)
                .ThenBy(item => item.Name)
                .ToList();
            ApplyFilter();
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    [RelayCommand]
    private void SelectFilter(AdminFilterChip? chip)
    {
        if (chip is null)
            return;
        _filterKey = chip.Key;
        ApplyFilter();
    }

    [RelayCommand]
    private Task DecrementStock(Product? product) => AdjustStockAsync(product, -1);

    [RelayCommand]
    private Task IncrementStock(Product? product) => AdjustStockAsync(product, 1);

    [RelayCommand]
    private Task AddTenStock(Product? product) => AdjustStockAsync(product, 10);

    private async Task AdjustStockAsync(Product? product, int delta)
    {
        if (product is null)
            return;

        var nextStock = Math.Max(0, product.Stock + delta);
        var updated = await Task.Run(() => _analytics.UpdateStock(product.Id, nextStock));
        if (updated is null)
        {
            await Shell.Current.DisplayAlert("Stok", "Stok güncellenemedi.", "Tamam");
            return;
        }

        var index = _all.FindIndex(item => item.Id == product.Id);
        if (index >= 0)
            _all[index] = updated;
        ApplyFilter();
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

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    partial void OnIsSidebarExpandedChanged(bool value)
    {
        OnPropertyChanged(nameof(SidebarWidth));
        OnPropertyChanged(nameof(SidebarToggleIcon));
    }

    private void ApplyFilter()
    {
        foreach (var chip in Filters)
        {
            chip.IsSelected = chip.Key == _filterKey;
            chip.Count = chip.Key switch
            {
                "low" => _all.Count(item => item.Stock <= 5),
                "out" => _all.Count(item => item.Stock <= 0),
                _ => _all.Count
            };
        }

        IEnumerable<Product> query = _filterKey switch
        {
            "low" => _all.Where(item => item.Stock <= 5),
            "out" => _all.Where(item => item.Stock <= 0),
            _ => _all
        };

        var term = SearchText.Trim();
        if (!string.IsNullOrWhiteSpace(term))
        {
            query = query.Where(item =>
                item.Name.Contains(term, StringComparison.CurrentCultureIgnoreCase)
                || item.Sku.Contains(term, StringComparison.CurrentCultureIgnoreCase));
        }

        VisibleProducts.Clear();
        foreach (var item in query.OrderBy(item => item.Stock).ThenBy(item => item.Name))
            VisibleProducts.Add(item);

        OnPropertyChanged(nameof(IsEmpty));
    }
}
