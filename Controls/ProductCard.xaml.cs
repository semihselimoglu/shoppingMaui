using System.ComponentModel;
using ShoppingMaui.Helpers;
using ShoppingMaui.Models;
using ShoppingMaui.Services;

namespace ShoppingMaui.Controls;

public partial class ProductCard : ContentView
{
    public static readonly BindableProperty AddCommandProperty =
        BindableProperty.Create(nameof(AddCommand), typeof(System.Windows.Input.ICommand), typeof(ProductCard));

    public static readonly BindableProperty CardWidthProperty =
        BindableProperty.Create(nameof(CardWidth), typeof(double), typeof(ProductCard), 148d);

    public System.Windows.Input.ICommand? AddCommand
    {
        get => (System.Windows.Input.ICommand?)GetValue(AddCommandProperty);
        set => SetValue(AddCommandProperty, value);
    }

    public double CardWidth
    {
        get => (double)GetValue(CardWidthProperty);
        set => SetValue(CardWidthProperty, value);
    }

    private CartService? _cart;
    private FavoritesService? _favorites;

    public ProductCard()
    {
        InitializeComponent();
        BindingContextChanged += (_, _) =>
        {
            RefreshQuantity();
            RefreshFavorite();
        };
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object? sender, EventArgs e)
    {
        _cart = IPlatformApplication.Current?.Services.GetService<CartService>();
        _favorites = IPlatformApplication.Current?.Services.GetService<FavoritesService>();
        if (_cart is not null)
            _cart.PropertyChanged += OnCartChanged;
        if (_favorites is not null)
            _favorites.PropertyChanged += OnFavoritesChanged;

        RefreshQuantity();
        RefreshFavorite();
    }

    private void OnUnloaded(object? sender, EventArgs e)
    {
        if (_cart is not null)
            _cart.PropertyChanged -= OnCartChanged;
        if (_favorites is not null)
            _favorites.PropertyChanged -= OnFavoritesChanged;
    }

    private void OnCartChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is not null && e.PropertyName != nameof(CartService.Count))
            return;

        MainThread.BeginInvokeOnMainThread(RefreshQuantity);
    }

    private void OnFavoritesChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is not null && e.PropertyName != nameof(FavoritesService.Count))
            return;

        MainThread.BeginInvokeOnMainThread(RefreshFavorite);
    }

    private void RefreshQuantity()
    {
        var quantity = GetCurrentQuantity();
        var inCart = quantity > 0;
        var soldOut = BindingContext is Product product && product.IsOutOfStock && !inCart;

        AddButton.IsVisible = !inCart && !soldOut;
        SoldOutBadge.IsVisible = soldOut;
        QtyStepper.IsVisible = inCart;
        QtyLabel.Text = quantity.ToString();
        TrashButton.IsVisible = quantity == 1;
        MinusButton.IsVisible = quantity > 1;
    }

    private void RefreshFavorite()
    {
        var isFavorite = BindingContext is Product product && _favorites?.Contains(product.Id) == true;
        FavoriteIcon.Text = isFavorite ? MaterialIcons.Favorite : MaterialIcons.FavoriteBorder;
        FavoriteIcon.TextColor = isFavorite
            ? (Color)Application.Current!.Resources["Error"]
            : (Color)Application.Current!.Resources["Outline"];
    }

    private int GetCurrentQuantity()
    {
        if (_cart is null || BindingContext is not Product product)
            return 0;

        return _cart.GetQuantity(product.Id);
    }

    private async void OnAddTapped(object? sender, TappedEventArgs e)
    {
        if (BindingContext is not Product product)
            return;

        if (product.IsOutOfStock)
        {
            await Shell.Current.DisplayAlert("Stok", "Bu ürün tükendi.", "Tamam");
            return;
        }

        if (AddCommand?.CanExecute(product) == true)
            AddCommand.Execute(product);
        else if (_cart is not null && !_cart.TryAdd(product, out var error))
            await Shell.Current.DisplayAlert("Stok", error, "Tamam");

        RefreshQuantity();
    }

    private async void OnIncrementTapped(object? sender, TappedEventArgs e)
    {
        if (BindingContext is not Product product)
            return;

        if (AddCommand?.CanExecute(product) == true)
            AddCommand.Execute(product);
        else if (_cart is not null && !_cart.TryAdd(product, out var error))
            await Shell.Current.DisplayAlert("Stok", error, "Tamam");

        RefreshQuantity();
    }

    private void OnDecrementTapped(object? sender, TappedEventArgs e)
    {
        if (BindingContext is not Product product)
            return;

        _cart?.Decrement(product);
        RefreshQuantity();
    }

    private void OnFavoriteTapped(object? sender, TappedEventArgs e)
    {
        if (BindingContext is not Product product)
            return;

        _favorites?.Toggle(product);
        RefreshFavorite();
    }

    private async void OnCardTapped(object? sender, TappedEventArgs e)
    {
        if (BindingContext is not Product product || string.IsNullOrWhiteSpace(product.Id))
            return;

        await Shell.Current.GoToAsync($"product?id={Uri.EscapeDataString(product.Id)}");
    }
}
