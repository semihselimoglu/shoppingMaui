using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShoppingMaui.Helpers;
using ShoppingMaui.Models;
using ShoppingMaui.Services;

namespace ShoppingMaui.ViewModels;

public partial class AdminCouriersViewModel : ObservableObject
{
    private readonly AuthService _auth;
    private readonly OrderService _orders;
    private bool _wasWide = true;
    private bool _hasMeasuredWidth;
    private int _editingId;
    private List<Courier> _all = [];

    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsSidebarExpanded { get; set; } = true;

    [ObservableProperty]
    public partial bool IsEditorOpen { get; set; }

    [ObservableProperty]
    public partial string EditorTitle { get; set; } = "Yeni kurye hesabı";

    [ObservableProperty]
    public partial string EditName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string EditPhone { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string EditEmail { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string EditPassword { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string EditorError { get; set; } = string.Empty;

    public double SidebarWidth => IsSidebarExpanded ? 260 : 72;
    public string SidebarToggleIcon => IsSidebarExpanded ? MaterialIcons.Menu : MaterialIcons.ChevronRight;
    public string Initials => _auth.Initials;
    public string AdminName => string.IsNullOrWhiteSpace(_auth.FullName) ? "Admin" : _auth.FullName;
    public bool IsEmpty => VisibleCouriers.Count == 0;
    public bool HasEditorError => !string.IsNullOrWhiteSpace(EditorError);
    public string ActiveSummary => "Kurye hesaplarını ekleyin. Siparişi “Kuryeye Ver” ile isim seçerek atarsınız.";
    public string ListFooter => $"{VisibleCouriers.Count} kurye";

    public string PasswordPlaceholder => _editingId == 0 ? "En az 6 karakter" : "Boş bırakırsanız değişmez";
    public ObservableCollection<Courier> VisibleCouriers { get; } = [];
    public ObservableCollection<AdminNavItem> NavItems { get; } = AdminNavigation.Items("couriers");

    public AdminCouriersViewModel(AuthService auth, OrderService orders)
    {
        _auth = auth;
        _orders = orders;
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
        _all = (await Task.Run(() => _auth.GetCouriers())).ToList();
        Refresh();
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
    private void StartCreate()
    {
        _editingId = 0;
        EditorTitle = "Yeni kurye hesabı";
        EditName = string.Empty;
        EditPhone = string.Empty;
        EditEmail = string.Empty;
        EditPassword = string.Empty;
        EditorError = string.Empty;
        OnPropertyChanged(nameof(PasswordPlaceholder));
        IsEditorOpen = true;
    }

    [RelayCommand]
    private void StartEdit(Courier? courier)
    {
        if (courier is null)
            return;

        _editingId = courier.Id;
        EditorTitle = "Kurye düzenle";
        EditName = courier.FullName;
        EditPhone = courier.Phone;
        EditEmail = courier.Email;
        EditPassword = string.Empty;
        EditorError = string.Empty;
        OnPropertyChanged(nameof(PasswordPlaceholder));
        IsEditorOpen = true;
    }

    [RelayCommand]
    private void CloseEditor() => IsEditorOpen = false;

    [RelayCommand]
    private void Save()
    {
        var ok = _editingId == 0
            ? _auth.TryCreateCourier(EditName, EditPhone, EditEmail, EditPassword, out var error)
            : _auth.TryUpdateCourier(_editingId, EditName, EditPhone, EditEmail, EditPassword, out error);
        if (!ok)
        {
            EditorError = error;
            return;
        }

        IsEditorOpen = false;
        ReloadOrders();
        Reload();
    }

    [RelayCommand]
    private async Task Delete(Courier? courier)
    {
        if (courier is null)
            return;

        var confirmed = await Shell.Current.DisplayAlert(
            "Kuryeyi sil",
            $"{courier.FullName} silinsin mi? Giriş yapamaz, yeni sipariş alamaz.",
            "Sil",
            "Vazgeç");
        if (!confirmed)
            return;

        if (!_auth.TryDeleteCourier(courier.Id, out var error))
        {
            await Shell.Current.DisplayAlert("Silinemedi", error, "Tamam");
            return;
        }

        if (_editingId == courier.Id)
            IsEditorOpen = false;

        ReloadOrders();
        Reload();
    }

    private void ReloadOrders()
    {
        _orders.ReloadAll();
        _orders.ReloadCourier();
    }

    partial void OnSearchTextChanged(string value) => Refresh();
    partial void OnEditorErrorChanged(string value) => OnPropertyChanged(nameof(HasEditorError));

    partial void OnIsSidebarExpandedChanged(bool value)
    {
        OnPropertyChanged(nameof(SidebarWidth));
        OnPropertyChanged(nameof(SidebarToggleIcon));
    }

    private void Refresh()
    {
        VisibleCouriers.Clear();
        var query = SearchText.Trim();
        foreach (var courier in _all)
        {
            if (query.Length > 0
                && !courier.FullName.Contains(query, StringComparison.CurrentCultureIgnoreCase)
                && !courier.Phone.Contains(query, StringComparison.OrdinalIgnoreCase)
                && !courier.Email.Contains(query, StringComparison.OrdinalIgnoreCase))
                continue;

            VisibleCouriers.Add(courier);
        }

        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(ListFooter));
    }
}
