using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShoppingMaui.Models;
using ShoppingMaui.Services;

namespace ShoppingMaui.ViewModels;

public partial class CartViewModel : ObservableObject
{
    private readonly CartService _cart;
    private readonly OrderService _orders;
    private readonly AddressService _addresses;

    public string AddressLabel => _addresses.Selected?.Title ?? "Adres ekle";
    public string AddressDetail => _addresses.Selected?.Detail ?? "Teslimat için adres seçin";

    [ObservableProperty]
    public partial string OrderNote { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CouponInput { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CouponError { get; set; } = string.Empty;

    [ObservableProperty]
    public partial PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;

    public bool IsCashSelected => PaymentMethod == PaymentMethod.Cash;
    public bool IsPosSelected => PaymentMethod == PaymentMethod.PosOnDelivery;

    public ObservableCollection<CartLine> Lines => _cart.Lines;
    public bool HasItems => _cart.HasItems;
    public bool IsEmpty => !_cart.HasItems;
    public bool HasDiscount => _cart.Discount > 0;
    public bool HasCoupon => _cart.HasCoupon;
    public bool HasCouponError => !string.IsNullOrWhiteSpace(CouponError);
    public string DiscountLabel => _cart.HasCoupon ? $"İndirim ({_cart.AppliedCouponCode})" : "İndirim";
    public string SubtotalText => $"₺{_cart.Subtotal:0.00}";
    public string DeliveryFeeText => $"₺{_cart.DeliveryFee:0.00}";
    public string DiscountText => $"-₺{_cart.Discount:0.00}";
    public string TotalText => $"₺{_cart.Total:0.00}";
    public string CheckoutButtonText => !HasItems
        ? "Sepet boş"
        : !_cart.IsStoreOpen
            ? "Şu an kapalıyız"
            : !_cart.MeetsMinCart
                ? $"Min. sepet • ₺{_cart.MinCartRemaining:0.00} kaldı"
                : $"Siparişi Tamamla  •  {TotalText}";

    public bool ShowClosedHint => HasItems && !_cart.IsStoreOpen;
    public bool ShowMinCartHint => HasItems && _cart.IsStoreOpen && !_cart.MeetsMinCart;
    public string ClosedHint => $"Mağaza şu an kapalı. Çalışma saati: {_cart.StoreHoursText}";
    public string MinCartHint =>
        $"Minimum sepet {_cart.MinCartAmount:0.00} ₺. Sigara ve alkol bu tutara dahil değildir. Kalan: ₺{_cart.MinCartRemaining:0.00}";

    public CartViewModel(CartService cart, OrderService orders, AddressService addresses)
    {
        _cart = cart;
        _orders = orders;
        _addresses = addresses;
        _cart.PropertyChanged += (_, _) => Refresh();
        Lines.CollectionChanged += (_, _) => Refresh();
        _addresses.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(AddressService.Selected) or null)
                RefreshAddress();
        };
        RefreshAddress();
    }

    public void Reload() => _ = ReloadAsync();

    public async Task ReloadAsync()
    {
        await _cart.SyncWithCatalogAsync();
        Refresh();
        RefreshAddress();
    }

    [RelayCommand]
    private async Task Increment(CartLine? line)
    {
        if (line is null)
            return;

        if (!_cart.TryIncrement(line, out var error))
            await Shell.Current.DisplayAlert("Stok", error, "Tamam");
    }

    [RelayCommand]
    private void Decrement(CartLine? line)
    {
        if (line is null)
            return;

        _cart.Decrement(line);
    }

    [RelayCommand(CanExecute = nameof(HasItems))]
    private async Task Checkout()
    {
        if (_addresses.Selected is null)
        {
            await Shell.Current.DisplayAlert("Adres", "Sipariş vermek için bir teslimat adresi seçin.", "Tamam");
            await Shell.Current.GoToAsync("addresses?pick=1");
            return;
        }

        if (!_cart.IsStoreOpen)
        {
            await Shell.Current.DisplayAlert("Kapalıyız", ClosedHint, "Tamam");
            return;
        }

        if (!_cart.MeetsMinCart)
        {
            await Shell.Current.DisplayAlert("Minimum sepet", MinCartHint, "Tamam");
            return;
        }

        var note = string.IsNullOrWhiteSpace(OrderNote)
            ? string.Empty
            : $"\nNot: {OrderNote.Trim()}";

        var order = _orders.Place(
            Lines.ToList(),
            OrderNote,
            PaymentMethod,
            _addresses.Selected.Title,
            _addresses.Selected.Detail,
            _cart.Subtotal,
            _cart.DeliveryFee,
            _cart.Discount,
            _cart.Total,
            out var error,
            _cart.AppliedCouponCode);

        if (order is null)
        {
            await Shell.Current.DisplayAlert("Sipariş", error, "Tamam");
            await _cart.SyncWithCatalogAsync();
            Refresh();
            return;
        }

        _cart.Clear();
        OrderNote = string.Empty;
        CouponInput = string.Empty;
        CouponError = string.Empty;

        await Shell.Current.DisplayAlert(
            "Sipariş alındı",
            $"Sipariş #{order.Number} hazırlanmaya başladı.{note}\nAdres: {order.AddressText}\nÖdeme: {order.PaymentLabel}\nToplam: {order.TotalText}",
            "Tamam");

        await Shell.Current.GoToAsync("//orders");
    }

    [RelayCommand]
    private void SelectPayment(string? method)
    {
        PaymentMethod = method == "pos"
            ? PaymentMethod.PosOnDelivery
            : PaymentMethod.Cash;
    }

    [RelayCommand]
    private void ApplyCoupon()
    {
        CouponError = string.Empty;
        if (!_cart.TryApplyCoupon(CouponInput, out var error))
        {
            CouponError = error;
            return;
        }

        CouponInput = string.Empty;
        Refresh();
    }

    [RelayCommand]
    private void RemoveCoupon()
    {
        CouponError = string.Empty;
        _cart.ClearCoupon();
        Refresh();
    }

    [RelayCommand]
    private static Task OpenAddresses() => Shell.Current.GoToAsync("addresses?pick=1");

    [RelayCommand]
    private static Task StartShopping() => Shell.Current.GoToAsync("//home");

    [RelayCommand]
    private static Task OpenNotifications() => Shell.Current.GoToAsync("notifications");

    private void Refresh()
    {
        OnPropertyChanged(nameof(HasItems));
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(HasDiscount));
        OnPropertyChanged(nameof(HasCoupon));
        OnPropertyChanged(nameof(DiscountLabel));
        OnPropertyChanged(nameof(SubtotalText));
        OnPropertyChanged(nameof(DeliveryFeeText));
        OnPropertyChanged(nameof(DiscountText));
        OnPropertyChanged(nameof(TotalText));
        OnPropertyChanged(nameof(CheckoutButtonText));
        OnPropertyChanged(nameof(ShowClosedHint));
        OnPropertyChanged(nameof(ShowMinCartHint));
        OnPropertyChanged(nameof(ClosedHint));
        OnPropertyChanged(nameof(MinCartHint));
        CheckoutCommand.NotifyCanExecuteChanged();
    }

    private void RefreshAddress()
    {
        OnPropertyChanged(nameof(AddressLabel));
        OnPropertyChanged(nameof(AddressDetail));
    }

    partial void OnCouponInputChanged(string value) => CouponError = string.Empty;
    partial void OnCouponErrorChanged(string value) => OnPropertyChanged(nameof(HasCouponError));

    partial void OnPaymentMethodChanged(PaymentMethod value)
    {
        OnPropertyChanged(nameof(IsCashSelected));
        OnPropertyChanged(nameof(IsPosSelected));
    }
}
