using System.Collections.ObjectModel;
using System.Collections.Specialized;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShoppingMaui.Helpers;
using ShoppingMaui.Models;
using ShoppingMaui.Services;

namespace ShoppingMaui.ViewModels;

public partial class AdminOrdersViewModel : ObservableObject
{
    private readonly OrderService _orders;
    private readonly AuthService _auth;
    private string _filterKey = "all";

    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial Order? SelectedOrder { get; set; }

    public string Initials => _auth.Initials;
    public string AdminName => string.IsNullOrWhiteSpace(_auth.FullName) ? "Admin" : _auth.FullName;
    public bool HasSelection => SelectedOrder is not null;
    public bool IsEmpty => VisibleOrders.Count == 0;
    public bool CanMarkPreparing => SelectedOrder?.CanMarkPreparing == true;
    public bool CanDispatch => SelectedOrder?.CanDispatch == true;
    public bool CanMarkDelivered => SelectedOrder?.CanMarkDelivered == true;
    public bool CanAdminCancel => SelectedOrder?.CanAdminCancel == true;
    public string ActiveSummary =>
        $"Toplam {_orders.AllOrders.Count} sipariş, {_orders.AllOrders.Count(item => item.IsActive)} aktif.";
    public string ListFooter => $"{VisibleOrders.Count} sipariş gösteriliyor";

    public ObservableCollection<Order> VisibleOrders { get; } = [];
    public ObservableCollection<AdminFilterChip> Filters { get; } = [];
    public ObservableCollection<AdminNavItem> NavItems { get; } =
    [
        new() { Key = "dashboard", Title = "Dashboard", Icon = MaterialIcons.Dashboard },
        new() { Key = "orders", Title = "Siparişler", Icon = MaterialIcons.ShoppingCart, IsActive = true },
        new() { Key = "products", Title = "Ürünler", Icon = MaterialIcons.Inventory },
        new() { Key = "categories", Title = "Kategoriler", Icon = MaterialIcons.Category },
        new() { Key = "campaigns", Title = "Kampanyalar", Icon = MaterialIcons.LocalOffer },
        new() { Key = "customers", Title = "Müşteriler", Icon = MaterialIcons.Group },
        new() { Key = "stock", Title = "Stok", Icon = MaterialIcons.Inventory },
        new() { Key = "couriers", Title = "Kuryeler / Teslimat", Icon = MaterialIcons.DirectionsBike },
        new() { Key = "reports", Title = "Raporlar", Icon = MaterialIcons.Analytics }
    ];

    public AdminOrdersViewModel(OrderService orders, AuthService auth)
    {
        _orders = orders;
        _auth = auth;
        Filters.Add(new AdminFilterChip { Key = "all", Title = "Tümü", IsSelected = true });
        Filters.Add(new AdminFilterChip { Key = "new", Title = "Yeni" });
        Filters.Add(new AdminFilterChip { Key = "preparing", Title = "Hazırlanıyor" });
        Filters.Add(new AdminFilterChip { Key = "ontheway", Title = "Yolda" });
        Filters.Add(new AdminFilterChip { Key = "delivered", Title = "Teslim Edildi" });
        Filters.Add(new AdminFilterChip { Key = "cancelled", Title = "İptal Edildi" });

        _orders.AllOrders.CollectionChanged += OnOrdersChanged;
        _auth.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(AuthService.FullName) or nameof(AuthService.IsLoggedIn) or null)
            {
                OnPropertyChanged(nameof(Initials));
                OnPropertyChanged(nameof(AdminName));
            }
        };
    }

    public void Reload()
    {
        _orders.AllOrders.CollectionChanged -= OnOrdersChanged;
        _orders.ReloadAll();
        _orders.AllOrders.CollectionChanged += OnOrdersChanged;
        Refresh();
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
    private void Select(Order? order)
    {
        SelectedOrder = order;
        NotifySelection();
    }

    [RelayCommand]
    private Task OpenNav(AdminNavItem? item)
    {
        if (item is null || item.IsActive)
            return Task.CompletedTask;

        return ComingSoon(item.Title);
    }

    [RelayCommand]
    private void CloseDrawer()
    {
        SelectedOrder = null;
        NotifySelection();
    }

    [RelayCommand]
    private static Task ComingSoon(string? title) =>
        Shell.Current.DisplayAlert(title ?? "Admin", "Bu bölüm sonraki adımda eklenecek.", "Tamam");

    [RelayCommand]
    private static Task CreateOrder() =>
        Shell.Current.DisplayAlert("Yeni Sipariş", "Bu bölüm sonraki adımda eklenecek.", "Tamam");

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
    private void MarkPreparing() => ChangeStatus(OrderStatus.Preparing);

    [RelayCommand]
    private void Dispatch() => ChangeStatus(OrderStatus.OnTheWay);

    [RelayCommand]
    private async Task MarkDelivered()
    {
        if (SelectedOrder is null)
            return;

        var confirmed = await Shell.Current.DisplayAlert(
            "Teslim Edildi",
            $"{SelectedOrder.DisplayNumber} teslim edildi olarak işaretlensin mi?",
            "Teslim Edildi",
            "Vazgeç");
        if (!confirmed)
            return;

        ChangeStatus(OrderStatus.Delivered);
    }

    [RelayCommand]
    private async Task Cancel()
    {
        if (SelectedOrder is null)
            return;

        var reason = await Shell.Current.DisplayPromptAsync(
            "Siparişi İptal Et",
            "İptal sebebini yazın.",
            "İptal Et",
            "Vazgeç",
            "Stok yok, müşteri talebi...");
        if (reason is null)
            return;

        ChangeStatus(OrderStatus.Cancelled, reason);
    }

    private void ChangeStatus(OrderStatus status, string? reason = null)
    {
        if (SelectedOrder is null)
            return;

        var updated = _orders.AdminSetStatus(SelectedOrder.Number, status, reason);
        if (updated is null)
        {
            Shell.Current.DisplayAlert("Güncellenemedi", "Bu sipariş için bu işlem yapılamaz.", "Tamam");
            return;
        }

        SelectedOrder = updated;
        Refresh();
        NotifySelection();
    }

    private void OnOrdersChanged(object? sender, NotifyCollectionChangedEventArgs e) =>
        MainThread.BeginInvokeOnMainThread(Refresh);

    partial void OnSearchTextChanged(string value) => Refresh();

    private void Refresh()
    {
        var selectedNumber = SelectedOrder?.Number;
        VisibleOrders.Clear();

        foreach (var order in _orders.AllOrders.Where(Matches))
            VisibleOrders.Add(order);

        if (selectedNumber is not null)
            SelectedOrder = VisibleOrders.FirstOrDefault(item => item.Number == selectedNumber)
                ?? _orders.AllOrders.FirstOrDefault(item => item.Number == selectedNumber);

        foreach (var chip in Filters)
        {
            chip.IsSelected = chip.Key == _filterKey;
            chip.Count = chip.Key == "all"
                ? _orders.AllOrders.Count
                : _orders.AllOrders.Count(item => StatusKey(item.Status) == chip.Key);
        }

        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(ActiveSummary));
        OnPropertyChanged(nameof(ListFooter));
        NotifySelection();
    }

    private bool Matches(Order order)
    {
        if (_filterKey != "all" && StatusKey(order.Status) != _filterKey)
            return false;

        var query = SearchText.Trim();
        if (query.Length == 0)
            return true;

        return order.Number.Contains(query, StringComparison.OrdinalIgnoreCase)
            || order.CustomerName.Contains(query, StringComparison.OrdinalIgnoreCase)
            || order.CustomerPhone.Contains(query, StringComparison.OrdinalIgnoreCase);
    }

    private static string StatusKey(OrderStatus status) => status switch
    {
        OrderStatus.New => "new",
        OrderStatus.Preparing => "preparing",
        OrderStatus.OnTheWay => "ontheway",
        OrderStatus.Delivered => "delivered",
        OrderStatus.Cancelled => "cancelled",
        _ => string.Empty
    };

    private void NotifySelection()
    {
        OnPropertyChanged(nameof(HasSelection));
        OnPropertyChanged(nameof(CanMarkPreparing));
        OnPropertyChanged(nameof(CanDispatch));
        OnPropertyChanged(nameof(CanMarkDelivered));
        OnPropertyChanged(nameof(CanAdminCancel));
        MarkPreparingCommand.NotifyCanExecuteChanged();
        DispatchCommand.NotifyCanExecuteChanged();
        MarkDeliveredCommand.NotifyCanExecuteChanged();
        CancelCommand.NotifyCanExecuteChanged();
    }
}
