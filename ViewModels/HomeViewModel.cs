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
    private readonly AddressService _addresses;
    private readonly NotificationService _notifications;
    private DateTime _loadedAt;
    private bool _loading;

    public string DeliveryAddress => _addresses.Selected?.Summary ?? "Adres ekle";

    public int NotificationCount => _notifications.UnreadCount;

    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    [ObservableProperty]
    public partial PromoBanner Banner { get; set; } = new();

    [ObservableProperty]
    public partial ImageSource? BannerImage { get; set; }

    public bool HasBannerImage => BannerImage is not null;

    partial void OnBannerImageChanged(ImageSource? value) =>
        OnPropertyChanged(nameof(HasBannerImage));

    public ObservableCollection<CategoryChip> Chips { get; } = [];
    public ObservableCollection<Product> CampaignProducts { get; } = [];
    public ObservableCollection<Category> Categories { get; } = [];
    public ObservableCollection<Product> FrequentProducts { get; } = [];

    public HomeViewModel(ICatalogService catalog, CartService cart, AddressService addresses, NotificationService notifications)
    {
        _catalog = catalog;
        _cart = cart;
        _addresses = addresses;
        _notifications = notifications;
        _addresses.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(AddressService.Selected) or null)
                OnPropertyChanged(nameof(DeliveryAddress));
        };
        _notifications.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(NotificationService.UnreadCount))
                OnPropertyChanged(nameof(NotificationCount));
        };
    }

    public Task EnsureLoadedAsync() => ReloadAsync(force: true);

    public void Reload() => _ = ReloadAsync();

    [RelayCommand]
    private Task RefreshAsync() => ReloadAsync(force: true);

    private async Task ReloadAsync(bool force = false)
    {
        if (_loading)
            return;

        if (!force && _loadedAt != default && DateTime.UtcNow - _loadedAt < TimeSpan.FromSeconds(20))
            return;

        _loading = true;
        IsRefreshing = true;
        try
        {
            var bannerTask = Task.Run(() => _catalog.GetBanner());
            var categoriesTask = Task.Run(() => _catalog.GetCategories());
            var campaignsTask = Task.Run(() => _catalog.GetCampaignProducts());
            var frequentTask = Task.Run(() => _catalog.GetFrequentProducts());
            var notificationsTask = Task.Run(() => _notifications.Reload());

            await Task.WhenAll(bannerTask, categoriesTask, campaignsTask, frequentTask, notificationsTask);

            Banner = bannerTask.Result;
            BannerImage = await Helpers.MediaImages.LoadAsync(Banner.ImageUrl);
            OnPropertyChanged(nameof(HasBannerImage));
            var categories = categoriesTask.Result;

            Chips.Clear();
            foreach (var chip in _catalog.GetChips())
                Chips.Add(chip);

            CampaignProducts.Clear();
            foreach (var product in campaignsTask.Result)
                CampaignProducts.Add(product);

            Categories.Clear();
            foreach (var category in categories)
                Categories.Add(category);

            FrequentProducts.Clear();
            foreach (var product in frequentTask.Result)
                FrequentProducts.Add(product);

            _loadedAt = DateTime.UtcNow;
        }
        finally
        {
            IsRefreshing = false;
            _loading = false;
        }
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
    private async Task AddToCart(Product? product)
    {
        if (product is null)
            return;

        if (!_cart.TryAdd(product, out var error))
            await Shell.Current.DisplayAlert("Stok", error, "Tamam");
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
    private static Task OpenAddresses() => Shell.Current.GoToAsync("addresses?pick=1");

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
