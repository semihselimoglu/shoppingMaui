using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShoppingMaui.Models;
using ShoppingMaui.Services;

namespace ShoppingMaui.ViewModels;

public partial class CategoryProductsViewModel : ObservableObject, IQueryAttributable
{
    private readonly ICatalogService _catalog;
    private readonly CartService _cart;

    [ObservableProperty]
    public partial string Title { get; set; } = "Ürünler";

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    public ObservableCollection<Product> Products { get; } = [];
    public bool HasItems => Products.Count > 0;
    public bool IsEmpty => !IsBusy && Products.Count == 0;

    public CategoryProductsViewModel(ICatalogService catalog, CartService cart)
    {
        _catalog = catalog;
        _cart = cart;
    }

    public async void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        Title = Read(query, "title") is { Length: > 0 } title
            ? Uri.UnescapeDataString(title)
            : "Ürünler";

        var search = Read(query, "q");
        var campaigns = Read(query, "campaigns") is "1" or "true";
        int.TryParse(Read(query, "categoryId"), out var categoryId);

        IsBusy = true;
        OnPropertyChanged(nameof(IsEmpty));
        try
        {
            var items = await Task.Run(() =>
                !string.IsNullOrWhiteSpace(search)
                    ? _catalog.SearchProducts(Uri.UnescapeDataString(search))
                    : campaigns
                        ? _catalog.GetCampaignProducts()
                        : categoryId > 0
                            ? _catalog.GetProductsByCategory(categoryId)
                            : []);

            Products.Clear();
            foreach (var product in items)
                Products.Add(product);
        }
        finally
        {
            IsBusy = false;
            OnPropertyChanged(nameof(HasItems));
            OnPropertyChanged(nameof(IsEmpty));
        }
    }

    [RelayCommand]
    private async Task AddToCart(Product? product)
    {
        if (product is null)
            return;

        if (!_cart.TryAdd(product, out var error))
            await Shell.Current.DisplayAlert("Stok", error, "Tamam");
    }

    [RelayCommand]
    private static Task GoBack() => Shell.Current.GoToAsync("..");

    private static string Read(IDictionary<string, object> query, string key)
        => query.TryGetValue(key, out var value) ? value?.ToString() ?? string.Empty : string.Empty;
}
