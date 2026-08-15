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

    [ObservableProperty]
    public partial string AddressLabel { get; set; } = "Ev";

    [ObservableProperty]
    public partial string AddressDetail { get; set; } = "Caferağa Mah. Moda Cd. N...";

    [ObservableProperty]
    public partial string OrderNote { get; set; } = string.Empty;

    public ObservableCollection<CartLine> Lines => _cart.Lines;
    public bool HasItems => _cart.HasItems;
    public bool IsEmpty => !_cart.HasItems;
    public bool HasDiscount => _cart.Discount > 0;
    public string SubtotalText => $"₺{_cart.Subtotal:0.00}";
    public string DeliveryFeeText => $"₺{_cart.DeliveryFee:0.00}";
    public string DiscountText => $"-₺{_cart.Discount:0.00}";
    public string TotalText => $"₺{_cart.Total:0.00}";
    public string CheckoutButtonText => $"Siparişi Tamamla  •  {TotalText}";

    public CartViewModel(CartService cart, OrderService orders)
    {
        _cart = cart;
        _orders = orders;
        _cart.PropertyChanged += (_, _) => Refresh();
        Lines.CollectionChanged += (_, _) => Refresh();
    }

    [RelayCommand]
    private void Increment(CartLine? line)
    {
        if (line is null)
            return;

        _cart.Increment(line);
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
        var note = string.IsNullOrWhiteSpace(OrderNote)
            ? string.Empty
            : $"\nNot: {OrderNote.Trim()}";

        var order = _orders.Place(
            Lines.ToList(),
            OrderNote,
            _cart.Subtotal,
            _cart.DeliveryFee,
            _cart.Discount,
            _cart.Total);

        _cart.Clear();
        OrderNote = string.Empty;

        await Shell.Current.DisplayAlert(
            "Sipariş alındı",
            $"Sipariş #{order.Number} hazırlanmaya başladı.{note}\nToplam: {order.TotalText}",
            "Tamam");

        await Shell.Current.GoToAsync("//orders");
    }

    [RelayCommand]
    private static Task StartShopping() => Shell.Current.GoToAsync("//home");

    [RelayCommand]
    private static Task OpenNotifications() => Shell.Current.GoToAsync("notifications");

    private void Refresh()
    {
        OnPropertyChanged(nameof(HasItems));
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(HasDiscount));
        OnPropertyChanged(nameof(SubtotalText));
        OnPropertyChanged(nameof(DeliveryFeeText));
        OnPropertyChanged(nameof(DiscountText));
        OnPropertyChanged(nameof(TotalText));
        OnPropertyChanged(nameof(CheckoutButtonText));
        CheckoutCommand.NotifyCanExecuteChanged();
    }
}
