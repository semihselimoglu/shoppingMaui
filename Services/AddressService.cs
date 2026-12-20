using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using ShoppingMaui.Helpers;
using ShoppingMaui.Models;
using ShoppingMaui.Services.Api;

namespace ShoppingMaui.Services;

public partial class AddressService : ObservableObject
{
    private readonly MarketApi _api;
    private readonly AuthService _auth;

    public ObservableCollection<DeliveryAddress> Addresses { get; } = [];

    [ObservableProperty]
    public partial DeliveryAddress? Selected { get; set; }

    public AddressService(MarketApi api, AuthService auth)
    {
        _api = api;
        _auth = auth;
        _auth.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(AuthService.UserId) or null)
                _ = Task.Run(Load);
        };
        _ = Task.Run(Load);
    }

    public DeliveryAddress? Find(string? id) =>
        string.IsNullOrWhiteSpace(id)
            ? null
            : Addresses.FirstOrDefault(item => item.Id == id);

    public DeliveryAddress Upsert(string? id, string title, string detail, bool isDefault)
    {
        if (_auth.UserId is null)
            throw new InvalidOperationException("Giriş yapılmadan adres kaydedilemez.");

        var saved = _api.Post<AddressDto>("api/addresses", new AddressRequest
        {
            Id = int.TryParse(id, out var existingId) ? existingId : null,
            Title = title,
            Detail = detail,
            IsDefault = isDefault
        });
        if (saved is null)
            throw new InvalidOperationException(string.IsNullOrWhiteSpace(_api.LastError)
                ? "Adres kaydedilemedi."
                : _api.LastError);

        Load();
        var mapped = Find(saved.Id.ToString());
        if (mapped is not null)
            Select(mapped);
        return mapped ?? throw new InvalidOperationException("Adres kaydedilemedi.");
    }

    public void Select(DeliveryAddress? address)
    {
        Selected = address;
        foreach (var item in Addresses)
            item.IsSelected = item.Id == address?.Id;

        if (int.TryParse(address?.Id, out var addressId))
            _auth.SetSelectedAddressId(addressId);
        else
            _auth.SetSelectedAddressId(null);

        Notify();
    }

    public void SetDefault(DeliveryAddress address)
    {
        if (!int.TryParse(address.Id, out var addressId))
            return;

        _api.Post($"api/addresses/{addressId}/default");
        Load();
    }

    public void Delete(DeliveryAddress address)
    {
        if (!int.TryParse(address.Id, out var addressId))
            return;

        _api.Delete($"api/addresses/{addressId}");
        Load();
    }

    private void Load()
    {
        var rows = _auth.UserId is null
            ? []
            : _api.Get<List<AddressDto>>("api/addresses") ?? [];

        UiThread.Invoke(() =>
        {
            Addresses.Clear();
            Selected = null;

            if (_auth.UserId is null)
            {
                Notify();
                return;
            }

            foreach (var row in rows)
            {
                Addresses.Add(new DeliveryAddress
                {
                    Id = row.Id.ToString(),
                    Title = row.Title,
                    Detail = row.Detail,
                    IsDefault = row.IsDefault
                });
            }

            var selected = Addresses.FirstOrDefault(item => item.Id == _auth.SelectedAddressId?.ToString())
                ?? Addresses.FirstOrDefault(item => item.IsDefault)
                ?? Addresses.FirstOrDefault();

            if (selected is not null)
            {
                Selected = selected;
                foreach (var item in Addresses)
                    item.IsSelected = item.Id == selected.Id;
            }

            Notify();
        });
    }

    private void Notify() => OnPropertyChanged(nameof(Selected));
}
