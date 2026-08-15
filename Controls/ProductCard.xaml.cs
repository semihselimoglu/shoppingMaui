using System.ComponentModel;
using System.Windows.Input;
using ShoppingMaui.Models;
using ShoppingMaui.Services;

namespace ShoppingMaui.Controls;

public partial class ProductCard : ContentView
{
    public static readonly BindableProperty AddCommandProperty =
        BindableProperty.Create(nameof(AddCommand), typeof(ICommand), typeof(ProductCard));

    public static readonly BindableProperty ToggleFavoriteCommandProperty =
        BindableProperty.Create(nameof(ToggleFavoriteCommand), typeof(ICommand), typeof(ProductCard));

    public static readonly BindableProperty ShowFavoriteButtonProperty =
        BindableProperty.Create(nameof(ShowFavoriteButton), typeof(bool), typeof(ProductCard), false);

    public static readonly BindableProperty CardWidthProperty =
        BindableProperty.Create(nameof(CardWidth), typeof(double), typeof(ProductCard), 148d);

    public ICommand? AddCommand
    {
        get => (ICommand?)GetValue(AddCommandProperty);
        set => SetValue(AddCommandProperty, value);
    }

    public ICommand? ToggleFavoriteCommand
    {
        get => (ICommand?)GetValue(ToggleFavoriteCommandProperty);
        set => SetValue(ToggleFavoriteCommandProperty, value);
    }

    public bool ShowFavoriteButton
    {
        get => (bool)GetValue(ShowFavoriteButtonProperty);
        set => SetValue(ShowFavoriteButtonProperty, value);
    }

    public double CardWidth
    {
        get => (double)GetValue(CardWidthProperty);
        set => SetValue(CardWidthProperty, value);
    }

    private CartService? _cart;

    public ProductCard()
    {
        InitializeComponent();
        BindingContextChanged += (_, _) => RefreshQuantity();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object? sender, EventArgs e)
    {
        _cart = IPlatformApplication.Current?.Services.GetService<CartService>();
        if (_cart is not null)
            _cart.PropertyChanged += OnCartChanged;

        RefreshQuantity();
    }

    private void OnUnloaded(object? sender, EventArgs e)
    {
        if (_cart is not null)
            _cart.PropertyChanged -= OnCartChanged;
    }

    private void OnCartChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is not null && e.PropertyName != nameof(CartService.Count))
            return;

        MainThread.BeginInvokeOnMainThread(RefreshQuantity);
    }

    private void RefreshQuantity()
    {
        var quantity = GetCurrentQuantity();
        var inCart = quantity > 0;

        AddButton.IsVisible = !inCart;
        QtyStepper.IsVisible = inCart;
        QtyLabel.Text = quantity.ToString();
        TrashButton.IsVisible = quantity == 1;
        MinusButton.IsVisible = quantity > 1;
    }

    private int GetCurrentQuantity()
    {
        if (_cart is null || BindingContext is not Product product)
            return 0;

        return _cart.GetQuantity(product.Id);
    }

    private void OnAddTapped(object? sender, TappedEventArgs e)
    {
        if (BindingContext is not Product product)
            return;

        if (AddCommand?.CanExecute(product) == true)
            AddCommand.Execute(product);
        else
            _cart?.Add(product);

        RefreshQuantity();
    }

    private void OnIncrementTapped(object? sender, TappedEventArgs e)
    {
        if (BindingContext is not Product product)
            return;

        if (AddCommand?.CanExecute(product) == true)
            AddCommand.Execute(product);
        else
            _cart?.Increment(product);

        RefreshQuantity();
    }

    private void OnDecrementTapped(object? sender, TappedEventArgs e)
    {
        if (BindingContext is not Product product)
            return;

        _cart?.Decrement(product);
        RefreshQuantity();
    }
}
