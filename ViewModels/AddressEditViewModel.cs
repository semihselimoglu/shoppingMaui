using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShoppingMaui.Services;

namespace ShoppingMaui.ViewModels;

public partial class AddressEditViewModel : ObservableObject, IQueryAttributable
{
    private readonly AddressService _addresses;
    private string? _id;

    [ObservableProperty]
    public partial string PageTitle { get; set; } = "Yeni Adres";

    [ObservableProperty]
    public partial string AddressTitle { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string AddressDetail { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsDefault { get; set; }

    public AddressEditViewModel(AddressService addresses)
    {
        _addresses = addresses;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        _id = query.TryGetValue("id", out var value)
            ? Uri.UnescapeDataString(value?.ToString() ?? string.Empty)
            : null;

        var existing = _addresses.Find(_id);
        if (existing is null)
        {
            _id = null;
            PageTitle = "Yeni Adres";
            AddressTitle = string.Empty;
            AddressDetail = string.Empty;
            IsDefault = _addresses.Addresses.Count == 0;
            return;
        }

        PageTitle = "Adresi Düzenle";
        AddressTitle = existing.Title;
        AddressDetail = existing.Detail;
        IsDefault = existing.IsDefault;
    }

    [RelayCommand]
    private static Task GoBack() => Shell.Current.GoToAsync("..");

    [RelayCommand]
    private async Task Save()
    {
        if (string.IsNullOrWhiteSpace(AddressTitle))
        {
            await Shell.Current.DisplayAlert("Adres", "Lütfen bir başlık yazın (Ev, İş vb.).", "Tamam");
            return;
        }

        if (string.IsNullOrWhiteSpace(AddressDetail))
        {
            await Shell.Current.DisplayAlert("Adres", "Lütfen açık adresi yazın.", "Tamam");
            return;
        }

        _addresses.Upsert(_id, AddressTitle, AddressDetail, IsDefault);
        await Shell.Current.GoToAsync("..");
    }
}
