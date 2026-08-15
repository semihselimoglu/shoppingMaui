using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShoppingMaui.Models;
using ShoppingMaui.Services;

namespace ShoppingMaui.ViewModels;

public partial class HomeViewModel : ObservableObject
{
    private readonly ICatalogService _catalog;
    private readonly CartService _cart;
    private readonly NotificationService _notifications;

    [ObservableProperty]
    public partial string DeliveryAddress { get; set; } = "Ev • Caferağa Mah. Moda Cd. No:12";

    public int NotificationCount => _notifications.UnreadCount;

    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    public PromoBanner Banner { get; }

    public ObservableCollection<CategoryChip> Chips { get; } = [];
    public ObservableCollection<Product> CampaignProducts { get; } = [];
    public ObservableCollection<Category> Categories { get; } = [];
    public ObservableCollection<Product> FrequentProducts { get; } = [];

    public HomeViewModel(ICatalogService catalog, CartService cart, NotificationService notifications)
    {
        _catalog = catalog;
        _cart = cart;
        _notifications = notifications;
        _notifications.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(NotificationService.UnreadCount))
                OnPropertyChanged(nameof(NotificationCount));
        };
        Banner = _catalog.GetBanner();

        foreach (var chip in _catalog.GetChips())
            Chips.Add(chip);

        foreach (var product in _catalog.GetCampaignProducts())
            CampaignProducts.Add(product);

        foreach (var category in _catalog.GetCategories())
            Categories.Add(category);

        foreach (var product in _catalog.GetFrequentProducts())
            FrequentProducts.Add(product);
    }

    [RelayCommand]
    private Task SelectChip(CategoryChip? chip)
    {
        if (chip is null)
            return Task.CompletedTask;

        foreach (var item in Chips)
            item.IsSelected = item.Id == chip.Id;

        if (chip.IsCampaigns)
            return OpenList("Kampanyalar", campaigns: true);

        if (chip.CategoryId is int categoryId)
            return OpenList(chip.Name, categoryId: categoryId);

        return Task.CompletedTask;
    }

    [RelayCommand]
    private void AddToCart(Product? product)
    {
        if (product is null)
            return;

        _cart.Add(product);
    }

    [RelayCommand]
    private Task Search()
    {
        if (string.IsNullOrWhiteSpace(SearchText))
            return Task.CompletedTask;

        var query = Uri.EscapeDataString(SearchText.Trim());
        return Shell.Current.GoToAsync($"category?title={Uri.EscapeDataString("Arama")}&q={query}");
    }

    [RelayCommand]
    private static Task OpenNotifications() => Shell.Current.GoToAsync("notifications");

    [RelayCommand]
    private Task OpenAllCampaigns() => OpenList("Kampanyalar", campaigns: true);

    [RelayCommand]
    private Task OpenCategory(Category? category)
    {
        if (category is null)
            return Task.CompletedTask;

        return OpenList(category.Name, categoryId: category.Id);
    }

    private static Task OpenList(string title, int? categoryId = null, bool campaigns = false)
    {
        var query = $"title={Uri.EscapeDataString(title)}";
        if (campaigns)
            query += "&campaigns=1";
        else if (categoryId is int id)
            query += $"&categoryId={id}";

        return Shell.Current.GoToAsync($"category?{query}");
    }
}
