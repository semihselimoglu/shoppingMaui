using ShoppingMaui.Services;

namespace ShoppingMaui.Controls;

public partial class BottomNavBar : ContentView
{
    public static readonly BindableProperty CurrentRouteProperty =
        BindableProperty.Create(
            nameof(CurrentRoute),
            typeof(string),
            typeof(BottomNavBar),
            "home",
            propertyChanged: (bindable, _, _) =>
            {
                if (bindable is BottomNavBar bar)
                    bar.ApplySelection();
            });

    public string CurrentRoute
    {
        get => (string)GetValue(CurrentRouteProperty);
        set => SetValue(CurrentRouteProperty, value);
    }

    public BottomNavBar()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private CartService? _cart;

    private void OnLoaded(object? sender, EventArgs e)
    {
        ApplySelection();
        _cart = IPlatformApplication.Current?.Services.GetService<CartService>();
        if (_cart is not null)
        {
            UpdateBadge(_cart.Count);
            _cart.PropertyChanged += OnCartChanged;
        }
    }

    private void OnUnloaded(object? sender, EventArgs e)
    {
        if (_cart is not null)
            _cart.PropertyChanged -= OnCartChanged;
    }

    private void OnCartChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(CartService.Count) || _cart is null)
            return;

        MainThread.BeginInvokeOnMainThread(() => UpdateBadge(_cart.Count));
    }

    private void UpdateBadge(int count)
    {
        CartBadge.IsVisible = count > 0;
        CartBadgeLabel.Text = count > 9 ? "9+" : count.ToString();
    }

    private void ApplySelection()
    {
        var primary = (Color)Application.Current!.Resources["Primary"];
        var outline = (Color)Application.Current.Resources["Outline"];

        SetTab(HomeIcon, HomeLabel, CurrentRoute == "home", primary, outline);
        SetTab(FavoritesIcon, FavoritesLabel, CurrentRoute == "favorites", primary, outline);
        SetTab(CartIcon, CartLabel, CurrentRoute == "cart", primary, outline);
        SetTab(OrdersIcon, OrdersLabel, CurrentRoute == "orders", primary, outline);
        SetTab(AccountIcon, AccountLabel, CurrentRoute == "account", primary, outline);
    }

    private static void SetTab(Label icon, Label label, bool selected, Color primary, Color outline)
    {
        var color = selected ? primary : outline;
        icon.TextColor = color;
        label.TextColor = color;
        icon.Opacity = selected ? 1 : 0.95;
    }

    private void OnHomeTapped(object? sender, TappedEventArgs e) => Navigate("home");
    private void OnFavoritesTapped(object? sender, TappedEventArgs e) => Navigate("favorites");
    private void OnCartTapped(object? sender, TappedEventArgs e) => Navigate("cart");
    private void OnOrdersTapped(object? sender, TappedEventArgs e) => Navigate("orders");
    private void OnAccountTapped(object? sender, TappedEventArgs e) => Navigate("account");

    private static async void Navigate(string route)
    {
        if (Shell.Current is null)
            return;

        await Shell.Current.GoToAsync($"//{route}");
    }
}
