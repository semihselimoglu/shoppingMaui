using System.Collections.ObjectModel;
using System.Collections.Specialized;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShoppingMaui.Models;
using ShoppingMaui.Services;

namespace ShoppingMaui.ViewModels;

public partial class OrdersViewModel : ObservableObject
{
    private readonly OrderService _orders;
    private readonly AddressService _addresses;

    [ObservableProperty]
    public partial bool IsActiveTab { get; set; } = true;

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    public string AddressLabel => _addresses.Selected?.Title ?? "Adres ekle";
    public string AddressDetail => _addresses.Selected?.Detail ?? "Teslimat için adres seçin";

    public ObservableCollection<Order> VisibleOrders { get; } = [];
    public bool IsEmpty => VisibleOrders.Count == 0;

    public OrdersViewModel(OrderService orders, AddressService addresses)
    {
        _orders = orders;
        _addresses = addresses;
        _orders.Orders.CollectionChanged += OnOrdersChanged;
        _addresses.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(AddressService.Selected) or null)
            {
                OnPropertyChanged(nameof(AddressLabel));
                OnPropertyChanged(nameof(AddressDetail));
            }
        };
        Refresh();
    }

    private void OnOrdersChanged(object? sender, NotifyCollectionChangedEventArgs e) =>
        MainThread.BeginInvokeOnMainThread(Refresh);

    partial void OnIsActiveTabChanged(bool value) => Refresh();

    [RelayCommand]
    private void ShowActive() => IsActiveTab = true;

    [RelayCommand]
    private void ShowPast() => IsActiveTab = false;

    [RelayCommand]
    private async Task RefreshOrdersAsync()
    {
        IsRefreshing = true;
        try
        {
            await Task.Run(() => _orders.Reload());
            Refresh();
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    [RelayCommand]
    private static Task OpenAddresses() => Shell.Current.GoToAsync("addresses?pick=1");

    [RelayCommand]
    private static Task OpenNotifications() => Shell.Current.GoToAsync("notifications");

    [RelayCommand]
    private static Task OpenDetail(Order? order)
    {
        if (order is null)
            return Task.CompletedTask;

        return Shell.Current.GoToAsync($"order?number={Uri.EscapeDataString(order.Number)}");
    }

    private void Refresh()
    {
        VisibleOrders.Clear();
        foreach (var order in _orders.Orders.Where(item => item.IsActive == IsActiveTab))
            VisibleOrders.Add(order);

        OnPropertyChanged(nameof(IsEmpty));
    }
}
