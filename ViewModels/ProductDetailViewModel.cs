using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShoppingMaui.Helpers;
using ShoppingMaui.Models;
using ShoppingMaui.Services;

namespace ShoppingMaui.ViewModels;

[QueryProperty(nameof(ProductId), "id")]
public partial class ProductDetailViewModel : ObservableObject
{
    private readonly ICatalogService _catalog;
    private readonly CartService _cart;
    private readonly FavoritesService _favorites;

    [ObservableProperty]
    public partial string ProductId { get; set; } = string.Empty;

    [ObservableProperty]
    public partial Product? Product { get; set; }

    public bool HasProduct => Product is not null;
    public bool HasDescription => !string.IsNullOrWhiteSpace(Product?.Description);
    public bool IsFavorite => Product is not null && _favorites.Contains(Product.Id);
    public string FavoriteIcon => IsFavorite ? MaterialIcons.Favorite : MaterialIcons.FavoriteBorder;
    public int Quantity => Product is null ? 0 : _cart.GetQuantity(Product.Id);
    public bool IsInCart => Quantity > 0;
    public bool CanAdd => Product is not null && !Product.IsOutOfStock && !IsInCart;
    public bool ShowSoldOut => Product is not null && Product.IsOutOfStock && !IsInCart;
    public string StockText => Product is null
        ? string.Empty
        : Product.IsOutOfStock
            ? "Tükendi"
            : $"Stokta {Product.Stock} {Product.Unit}";

    public ProductDetailViewModel(ICatalogService catalog, CartService cart, FavoritesService favorites)
    {
        _catalog = catalog;
        _cart = cart;
        _favorites = favorites;
        _cart.PropertyChanged += (_, _) => MainThread.BeginInvokeOnMainThread(NotifyCartState);
        _favorites.PropertyChanged += (_, _) => MainThread.BeginInvokeOnMainThread(NotifyFavoriteState);
    }

    partial void OnProductIdChanged(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return;
        _ = LoadAsync(value);
    }

    private async Task LoadAsync(string id)
    {
        Product = await Task.Run(() => _catalog.GetProduct(id));
        OnPropertyChanged(nameof(HasProduct));
        OnPropertyChanged(nameof(HasDescription));
        OnPropertyChanged(nameof(StockText));
        NotifyCartState();
        NotifyFavoriteState();
    }

    [RelayCommand]
    private static Task GoBack() => Shell.Current.GoToAsync("..");

    [RelayCommand]
    private void ToggleFavorite()
    {
        if (Product is null)
            return;
        _favorites.Toggle(Product);
        NotifyFavoriteState();
    }

    [RelayCommand]
    private async Task AddOrIncrement()
    {
        if (Product is null)
            return;

        if (!_cart.TryAdd(Product, out var error))
            await Shell.Current.DisplayAlert("Stok", error, "Tamam");

        NotifyCartState();
    }

    [RelayCommand]
    private void Decrement()
    {
        if (Product is null)
            return;
        _cart.Decrement(Product);
        NotifyCartState();
    }

    [RelayCommand]
    private static Task OpenCart() => Shell.Current.GoToAsync("//cart");

    private void NotifyCartState()
    {
        OnPropertyChanged(nameof(Quantity));
        OnPropertyChanged(nameof(IsInCart));
        OnPropertyChanged(nameof(CanAdd));
        OnPropertyChanged(nameof(ShowSoldOut));
    }

    private void NotifyFavoriteState()
    {
        OnPropertyChanged(nameof(IsFavorite));
        OnPropertyChanged(nameof(FavoriteIcon));
    }
}
