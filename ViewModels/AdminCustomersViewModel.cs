using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShoppingMaui.Helpers;
using ShoppingMaui.Models;
using ShoppingMaui.Services;

namespace ShoppingMaui.ViewModels;

public partial class AdminCustomersViewModel : ObservableObject
{
    private readonly AdminAnalyticsService _analytics;
    private readonly AuthService _auth;
    private List<AdminCustomerSummary> _all = [];

    [ObservableProperty]
    public partial bool IsSidebarExpanded { get; set; } = true;

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    public double SidebarWidth => IsSidebarExpanded ? 240 : 68;
    public string SidebarToggleIcon => IsSidebarExpanded ? MaterialIcons.MenuOpen : MaterialIcons.Menu;
    public int TotalCount => _all.Count;
    public bool IsEmpty => VisibleCustomers.Count == 0;

    public ObservableCollection<AdminNavItem> NavItems { get; } = AdminNavigation.Items("customers");
    public ObservableCollection<AdminCustomerSummary> VisibleCustomers { get; } = [];

    public AdminCustomersViewModel(AdminAnalyticsService analytics, AuthService auth)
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
            _all = (await Task.Run(() => _analytics.GetCustomers())).ToList();
            ApplyFilter();
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    [RelayCommand]
    private static async Task CallCustomer(AdminCustomerSummary? customer)
    {
        if (customer is null || string.IsNullOrWhiteSpace(customer.Phone))
            return;

        try
        {
            if (PhoneDialer.Default.IsSupported)
            {
                PhoneDialer.Default.Open(customer.Phone);
                return;
            }
        }
        catch
        {
        }

        await Shell.Current.DisplayAlert(customer.FullName, customer.Phone, "Tamam");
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
        var term = SearchText.Trim();
        var filtered = string.IsNullOrWhiteSpace(term)
            ? _all
            : _all.Where(item =>
                item.FullName.Contains(term, StringComparison.CurrentCultureIgnoreCase)
                || item.Phone.Contains(term, StringComparison.CurrentCultureIgnoreCase)
                || item.Email.Contains(term, StringComparison.CurrentCultureIgnoreCase)).ToList();

        VisibleCustomers.Clear();
        foreach (var item in filtered)
            VisibleCustomers.Add(item);

        OnPropertyChanged(nameof(TotalCount));
        OnPropertyChanged(nameof(IsEmpty));
    }
}
