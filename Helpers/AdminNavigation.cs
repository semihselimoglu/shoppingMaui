using System.Collections.ObjectModel;
using ShoppingMaui.Models;

namespace ShoppingMaui.Helpers;

public static class AdminNavigation
{
    public static ObservableCollection<AdminNavItem> Items(string activeKey) =>
    [
        new() { Key = "dashboard", Title = "Dashboard", Icon = MaterialIcons.Dashboard, IsActive = activeKey == "dashboard" },
        new() { Key = "orders", Title = "Siparişler", Icon = MaterialIcons.ShoppingCart, IsActive = activeKey == "orders" },
        new() { Key = "products", Title = "Ürünler", Icon = MaterialIcons.Inventory, IsActive = activeKey == "products" },
        new() { Key = "categories", Title = "Kategoriler", Icon = MaterialIcons.Category, IsActive = activeKey == "categories" },
        new() { Key = "campaigns", Title = "Kampanyalar", Icon = MaterialIcons.LocalOffer, IsActive = activeKey == "campaigns" },
        new() { Key = "customers", Title = "Müşteriler", Icon = MaterialIcons.Group, IsActive = activeKey == "customers" },
        new() { Key = "stock", Title = "Stok", Icon = MaterialIcons.Inventory, IsActive = activeKey == "stock" },
        new() { Key = "couriers", Title = "Kuryeler / Teslimat", Icon = MaterialIcons.DirectionsBike, IsActive = activeKey == "couriers" },
        new() { Key = "settings", Title = "Ayarlar", Icon = MaterialIcons.Settings, IsActive = activeKey == "settings" },
        new() { Key = "reports", Title = "Raporlar", Icon = MaterialIcons.Analytics, IsActive = activeKey == "reports" }
    ];

    public static Task OpenAsync(string? key)
    {
        return key switch
        {
            "dashboard" => Shell.Current.GoToAsync("//admin-dashboard"),
            "orders" => Shell.Current.GoToAsync("//admin-orders"),
            "products" => Shell.Current.GoToAsync("//admin-products"),
            "categories" => Shell.Current.GoToAsync("//admin-categories"),
            "campaigns" => Shell.Current.GoToAsync("//admin-campaigns"),
            "customers" => Shell.Current.GoToAsync("//admin-customers"),
            "stock" => Shell.Current.GoToAsync("//admin-stock"),
            "couriers" => Shell.Current.GoToAsync("//admin-couriers"),
            "settings" => Shell.Current.GoToAsync("//admin-settings"),
            "reports" => Shell.Current.GoToAsync("//admin-reports"),
            _ => Shell.Current.DisplayAlert(key ?? "Admin", "Bu bölüm sonraki adımda eklenecek.", "Tamam")
        };
    }

    public static Task ComingSoon(string? title)
    {
        if (string.Equals(title, "Ayarlar", StringComparison.OrdinalIgnoreCase))
            return OpenAsync("settings");

        return Shell.Current.DisplayAlert(title ?? "Admin", "Bu bölüm sonraki adımda eklenecek.", "Tamam");
    }
}
