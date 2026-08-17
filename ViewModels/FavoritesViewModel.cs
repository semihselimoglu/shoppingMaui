using System.Collections.ObjectModel;
using System.Collections.Specialized;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShoppingMaui.Models;
using ShoppingMaui.Services;

namespace ShoppingMaui.ViewModels;

public partial class FavoritesViewModel : ObservableObject
{
    private readonly FavoritesService _favorites;
    private readonly CartService _cart;

    public ObservableCollection<Product> Products => _favorites.Items;
    public bool IsEmpty => Products.Count == 0;
    public bool HasItems => Products.Count > 0;

    public FavoritesViewModel(FavoritesService favorites, CartService cart)
    {
        _favorites = favorites;
        _cart = cart;
        Products.CollectionChanged += OnProductsChanged;
    }

    private void OnProductsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(HasItems));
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
    private void ToggleFavorite(Product? product)
    {
        if (product is null)
            return;

        _favorites.Remove(product);
    }

    [RelayCommand]
    private static Task StartShopping() => Shell.Current.GoToAsync("//home");

    [RelayCommand]
    private static Task OpenNotifications() => Shell.Current.GoToAsync("notifications");
}
