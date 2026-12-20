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
    private bool _wasWide = true;
    private bool _hasMeasuredWidth;
    private double _pageWidth;

    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial Order? SelectedOrder { get; set; }

    [ObservableProperty]
    public partial bool IsSidebarExpanded { get; set; } = true;

    public double SidebarWidth => IsSidebarExpanded ? 260 : 72;
    public string SidebarToggleIcon => IsSidebarExpanded ? MaterialIcons.Menu : MaterialIcons.ChevronRight;
    public double TableWidth { get; private set; } = 960;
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
    public ObservableCollection<AdminNavItem> NavItems { get; } = AdminNavigation.Items("orders");

    public AdminOrdersViewModel(OrderService orders, AuthService auth)
    {
        _orders = orders;
        _auth = auth;
        Filters.Add(new AdminFilterChip { Key = "all", Title = "Tümü", IsSelected = true });
        Filters.Add(new AdminFilterChip { Key = "new", Title = "Yeni" });
        Filters.Add(new AdminFilterChip { Key = "preparing", Title = "Hazırlanıyor" });
        Filters.Add(new AdminFilterChip { Key = "ontheway", Title = "Yolda" });
        Filters.Add(new AdminFilterChip { Key = "delivered", Title = "Teslim Edildi" });
        Filters.Add(new AdminFilterChip { Key = "failed", Title = "Teslim edilemedi" });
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

    public void Reload() => _ = ReloadAsync();

    public async Task ReloadAsync()
    {
        _orders.AllOrders.CollectionChanged -= OnOrdersChanged;
        await Task.Run(() => _orders.ReloadAll());
        _orders.AllOrders.CollectionChanged += OnOrdersChanged;
        Refresh();
    }

    [RelayCommand]
    private void ToggleSidebar() => IsSidebarExpanded = !IsSidebarExpanded;

    public void AdaptToWidth(double width)
    {
        if (width <= 0)
            return;

        _pageWidth = width;
        var isWide = width >= 960;
        if (!_hasMeasuredWidth)
        {
            _hasMeasuredWidth = true;
            _wasWide = isWide;
            if (!isWide)
                IsSidebarExpanded = false;
            UpdateTableWidth();
            return;
        }

        if (_wasWide && !isWide)
            IsSidebarExpanded = false;

        _wasWide = isWide;
        UpdateTableWidth();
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

        return AdminNavigation.OpenAsync(item.Key);
    }

    [RelayCommand]
    private void CloseDrawer()
    {
        SelectedOrder = null;
        NotifySelection();
    }

    [RelayCommand]
    private static Task ComingSoon(string? title) => AdminNavigation.ComingSoon(title);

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
    private async Task Dispatch()
    {
        if (SelectedOrder is null)
            return;

        var couriers = _auth.GetCouriers();
        if (couriers.Count == 0)
        {
            await Shell.Current.DisplayAlert(
                "Kurye yok",
                "Önce Kuryeler / Teslimat bölümünden bir kurye hesabı ekleyin.",
                "Tamam");
            return;
        }

        var chosen = await Shell.Current.DisplayActionSheet(
            "Kurye seç",
            "Vazgeç",
            null,
            couriers.Select(item => item.PickerLabel).ToArray());
        if (string.IsNullOrWhiteSpace(chosen) || chosen == "Vazgeç")
            return;

        var courier = couriers.FirstOrDefault(item => item.PickerLabel == chosen);
        if (courier is null)
            return;

        var updated = _orders.AdminDispatch(SelectedOrder.Number, courier, out var error);
        if (updated is null)
        {
            await Shell.Current.DisplayAlert("Güncellenemedi", string.IsNullOrWhiteSpace(error)
                ? "Bu sipariş için bu işlem yapılamaz."
                : error, "Tamam");
            return;
        }

        SelectedOrder = updated;
        Refresh();
        NotifySelection();
    }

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
        OrderStatus.DeliveryFailed => "failed",
        OrderStatus.Cancelled => "cancelled",
        _ => string.Empty
    };

    partial void OnIsSidebarExpandedChanged(bool value)
    {
        OnPropertyChanged(nameof(SidebarWidth));
        OnPropertyChanged(nameof(SidebarToggleIcon));
        UpdateTableWidth();
    }

    private void UpdateTableWidth()
    {
        if (_pageWidth <= 0)
            return;

        var drawer = HasSelection ? 360 : 0;
        var next = Math.Max(960, _pageWidth - SidebarWidth - drawer - 32);
        if (Math.Abs(next - TableWidth) < 0.5)
            return;

        TableWidth = next;
        OnPropertyChanged(nameof(TableWidth));
    }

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
        UpdateTableWidth();
    }
}
