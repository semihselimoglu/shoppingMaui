using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShoppingMaui.Models;
using ShoppingMaui.Services;

namespace ShoppingMaui.ViewModels;

public partial class AddressesViewModel : ObservableObject, IQueryAttributable
{
    private readonly AddressService _addresses;

    [ObservableProperty]
    public partial bool IsPicker { get; set; }

    public ObservableCollection<DeliveryAddress> Addresses => _addresses.Addresses;
    public bool IsEmpty => Addresses.Count == 0;
    public bool HasItems => Addresses.Count > 0;
    public string PageTitle => IsPicker ? "Teslimat Adresi" : "Adreslerim";

    public AddressesViewModel(AddressService addresses)
    {
        _addresses = addresses;
        Addresses.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(IsEmpty));
            OnPropertyChanged(nameof(HasItems));
        };
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        IsPicker = query.TryGetValue("pick", out var value)
            && value?.ToString() is "1" or "true";
        OnPropertyChanged(nameof(PageTitle));
    }

    [RelayCommand]
    private static Task GoBack() => Shell.Current.GoToAsync("..");

    [RelayCommand]
    private static Task Add() => Shell.Current.GoToAsync("address");

    [RelayCommand]
    private static Task Edit(DeliveryAddress? address)
    {
        if (address is null)
            return Task.CompletedTask;

        return Shell.Current.GoToAsync($"address?id={Uri.EscapeDataString(address.Id)}");
    }

    [RelayCommand]
    private async Task Select(DeliveryAddress? address)
    {
        if (address is null)
            return;

        _addresses.Select(address);

        if (IsPicker)
            await Shell.Current.GoToAsync("..");
    }

    [RelayCommand]
    private async Task Delete(DeliveryAddress? address)
    {
        if (address is null)
            return;

        var confirmed = await Shell.Current.DisplayAlert(
            "Adresi Sil",
            $"“{address.Title}” adresini silmek istiyor musunuz?",
            "Sil",
            "Vazgeç");

        if (confirmed)
            _addresses.Delete(address);
    }
}
