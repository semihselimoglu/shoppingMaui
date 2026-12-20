using System.Collections.ObjectModel;
using System.Collections.Specialized;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShoppingMaui.Models;
using ShoppingMaui.Services;

namespace ShoppingMaui.ViewModels;

public partial class CourierOrdersViewModel : ObservableObject
{
    private readonly OrderService _orders;
    private readonly AuthService _auth;
    private string _filterKey = "ontheway";

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    public string CourierName => string.IsNullOrWhiteSpace(_auth.FullName) ? "Kurye" : _auth.FullName;
    public string Initials => _auth.Initials;
    public bool IsEmpty => VisibleOrders.Count == 0;
    public string EmptyText => _filterKey switch
    {
        "delivered" => "Teslim edilmiş sipariş yok.",
        "failed" => "Teslim edilemeyen sipariş yok.",
        _ => "Yolda sipariş yok."
    };

    public ObservableCollection<Order> VisibleOrders { get; } = [];
    public ObservableCollection<AdminFilterChip> Filters { get; } = [];

    public CourierOrdersViewModel(OrderService orders, AuthService auth)
    {
        _orders = orders;
        _auth = auth;
        Filters.Add(new AdminFilterChip { Key = "ontheway", Title = "Yolda", IsSelected = true });
        Filters.Add(new AdminFilterChip { Key = "delivered", Title = "Teslim" });
        Filters.Add(new AdminFilterChip { Key = "failed", Title = "Teslim edilemedi" });

        _orders.CourierOrders.CollectionChanged += OnOrdersChanged;
        _auth.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(AuthService.FullName) or nameof(AuthService.IsLoggedIn) or null)
            {
                OnPropertyChanged(nameof(CourierName));
                OnPropertyChanged(nameof(Initials));
            }
        };
        Refresh();
    }

    public void Reload() => _ = ReloadAsync();

    public async Task ReloadAsync()
    {
        _orders.CourierOrders.CollectionChanged -= OnOrdersChanged;
        await Task.Run(() => _orders.ReloadCourier());
        _orders.CourierOrders.CollectionChanged += OnOrdersChanged;
        Refresh();
    }

    [RelayCommand]
    private async Task RefreshOrdersAsync()
    {
        IsRefreshing = true;
        try
        {
            await Task.Run(() =>
            {
                _orders.CourierOrders.CollectionChanged -= OnOrdersChanged;
                _orders.ReloadCourier();
                _orders.CourierOrders.CollectionChanged += OnOrdersChanged;
            });
            Refresh();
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
        Refresh();
    }

    [RelayCommand]
    private async Task MarkDelivered(Order? order)
    {
        if (order is null)
            return;

        var confirmed = await Shell.Current.DisplayAlert(
            "Teslim edildi",
            $"{order.DisplayNumber} teslim edildi olarak işaretlensin mi?",
            "Teslim edildi",
            "Vazgeç");
        if (!confirmed)
            return;

        if (_orders.CourierMarkDelivered(order.Number) is null)
            await Shell.Current.DisplayAlert("Güncellenemedi", "Bu sipariş için bu işlem yapılamaz.", "Tamam");
    }

    [RelayCommand]
    private async Task MarkFailed(Order? order)
    {
        if (order is null)
            return;

        var reason = await Shell.Current.DisplayPromptAsync(
            "Teslim edilemedi",
            "Sebebi yazın.",
            "Kaydet",
            "Vazgeç",
            "Adres bulunamadı, müşteri yok...");
        if (reason is null)
            return;

        if (string.IsNullOrWhiteSpace(reason))
        {
            await Shell.Current.DisplayAlert("Eksik bilgi", "Teslim edilememe sebebini yazın.", "Tamam");
            return;
        }

        if (_orders.CourierMarkFailed(order.Number, reason) is null)
            await Shell.Current.DisplayAlert("Güncellenemedi", "Bu sipariş için bu işlem yapılamaz.", "Tamam");
    }

    [RelayCommand]
    private static async Task Call(Order? order)
    {
        if (order is null || string.IsNullOrWhiteSpace(order.CustomerPhone))
            return;

        try
        {
            if (PhoneDialer.Default.IsSupported)
            {
                PhoneDialer.Default.Open(order.CustomerPhone);
                return;
            }
        }
        catch
        {
            // Windows may not support the dialer; show the number instead.
        }

        await Shell.Current.DisplayAlert("Müşteri telefonu", order.CustomerPhone, "Tamam");
    }

    [RelayCommand]
    private static async Task OpenMap(Order? order)
    {
        if (order is null)
            return;

        var query = string.IsNullOrWhiteSpace(order.AddressDetail) ? order.AddressText : order.AddressDetail;
        if (string.IsNullOrWhiteSpace(query))
            return;

        try
        {
            var url = $"https://www.google.com/maps/search/?api=1&query={Uri.EscapeDataString(query)}";
            await Launcher.Default.OpenAsync(url);
        }
        catch
        {
            await Shell.Current.DisplayAlert("Adres", query, "Tamam");
        }
    }

    [RelayCommand]
    private async Task Logout()
    {
        var confirmed = await Shell.Current.DisplayAlert(
            "Çıkış Yap",
            "Kurye panelinden çıkmak istiyor musunuz?",
            "Çıkış Yap",
            "Vazgeç");
        if (!confirmed)
            return;

        _auth.Logout();
        await Shell.Current.GoToAsync("//login");
    }

    private void OnOrdersChanged(object? sender, NotifyCollectionChangedEventArgs e) =>
        MainThread.BeginInvokeOnMainThread(Refresh);

    private void Refresh()
    {
        VisibleOrders.Clear();
        foreach (var order in _orders.CourierOrders.Where(Matches))
            VisibleOrders.Add(order);

        foreach (var chip in Filters)
        {
            chip.IsSelected = chip.Key == _filterKey;
            chip.Count = _orders.CourierOrders.Count(item => StatusKey(item.Status) == chip.Key);
        }

        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(EmptyText));
    }

    private bool Matches(Order order) => StatusKey(order.Status) == _filterKey;

    private static string StatusKey(OrderStatus status) => status switch
    {
        OrderStatus.OnTheWay => "ontheway",
        OrderStatus.Delivered => "delivered",
        OrderStatus.DeliveryFailed => "failed",
        _ => string.Empty
    };
}
