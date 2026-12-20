using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShoppingMaui.Models;
using ShoppingMaui.Services;

namespace ShoppingMaui.ViewModels;

public partial class OrderDetailViewModel : ObservableObject, IQueryAttributable
{
    private readonly OrderService _orders;

    [ObservableProperty]
    public partial Order? Order { get; set; }

    [ObservableProperty]
    public partial string CancelReason { get; set; } = string.Empty;

    public bool HasOrder => Order is not null;
    public bool CanCancel => Order?.CanCancel == true;
    public bool HasCancelReason => Order?.HasCancelReason == true;
    public bool HasFailReason => Order?.HasFailReason == true;

    public OrderDetailViewModel(OrderService orders)
    {
        _orders = orders;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        var number = query.TryGetValue("number", out var value)
            ? Uri.UnescapeDataString(value?.ToString() ?? string.Empty)
            : string.Empty;

        Order = string.IsNullOrWhiteSpace(number) ? null : _orders.Find(number);
        NotifyOrderFlags();
    }

    [RelayCommand]
    private static Task GoBack() => Shell.Current.GoToAsync("..");

    [RelayCommand(CanExecute = nameof(CanCancel))]
    private async Task Cancel()
    {
        if (Order is null)
            return;

        if (string.IsNullOrWhiteSpace(CancelReason))
        {
            await Shell.Current.DisplayAlert("İptal", "Lütfen iptal sebebini yazın.", "Tamam");
            return;
        }

        var confirmed = await Shell.Current.DisplayAlert(
            "Siparişi İptal Et",
            "Bu siparişi iptal etmek istiyor musunuz?",
            "İptal Et",
            "Vazgeç");

        if (!confirmed)
            return;

        var updated = _orders.Cancel(Order.Number, CancelReason);
        if (updated is null)
        {
            await Shell.Current.DisplayAlert(
                "İptal edilemedi",
                "Bu sipariş artık iptal edilemez.",
                "Tamam");
            Order = _orders.Find(Order.Number);
            NotifyOrderFlags();
            return;
        }

        Order = updated;
        CancelReason = string.Empty;
        NotifyOrderFlags();
        await Shell.Current.DisplayAlert(
            "Sipariş iptal edildi",
            "Ürünler sepete geri alındı. Düzenleyip yeniden sipariş verebilirsiniz.",
            "Tamam");
    }

    partial void OnOrderChanged(Order? value) => NotifyOrderFlags();

    private void NotifyOrderFlags()
    {
        OnPropertyChanged(nameof(HasOrder));
        OnPropertyChanged(nameof(CanCancel));
        OnPropertyChanged(nameof(HasCancelReason));
        OnPropertyChanged(nameof(HasFailReason));
        CancelCommand.NotifyCanExecuteChanged();
    }
}
