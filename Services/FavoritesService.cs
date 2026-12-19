using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using ShoppingMaui.Models;
using ShoppingMaui.Services.Api;

namespace ShoppingMaui.Services;

public partial class FavoritesService : ObservableObject
{
    private readonly MarketApi _api;
    private readonly AuthService _auth;

    public ObservableCollection<Product> Items { get; } = [];

    [ObservableProperty]
    public partial int Count { get; private set; }

    public FavoritesService(MarketApi api, AuthService auth)
    {
        _api = api;
        _auth = auth;
        _auth.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(AuthService.UserId) or null)
                Load();
        };
        Load();
    }

    public bool Contains(string productId) =>
        Items.Any(item => item.Id == productId);

    public void Toggle(Product product)
    {
        if (Contains(product.Id))
            Remove(product);
        else
            Add(product);
    }

    public void Add(Product product)
    {
        if (_auth.UserId is null || Contains(product.Id))
            return;

        if (!_api.Post($"api/favorites/{Uri.EscapeDataString(product.Id)}"))
            return;

        Items.Insert(0, product);
        Count = Items.Count;
    }

    public void Remove(Product product)
    {
        if (_auth.UserId is null)
            return;

        if (!_api.Delete($"api/favorites/{Uri.EscapeDataString(product.Id)}"))
            return;

        var match = Items.FirstOrDefault(item => item.Id == product.Id);
        if (match is not null)
            Items.Remove(match);

        Count = Items.Count;
    }

    public void Reload() => Load();

    private void Load()
    {
        Items.Clear();
        if (_auth.UserId is not null)
        {
            var rows = _api.Get<List<ProductDto>>("api/favorites") ?? [];
            foreach (var row in rows)
                Items.Add(MapProduct(row));
        }

        Count = Items.Count;
    }

    private static Product MapProduct(ProductDto item) => new()
    {
        Id = item.Id,
        CategoryId = item.CategoryId,
        CategoryName = item.CategoryName,
        Name = item.Name,
        Description = item.Description,
        Sku = item.Sku,
        Unit = item.Unit,
        Price = item.Price,
        OriginalPrice = item.OriginalPrice,
        ImageUrl = item.ImageUrl,
        Badge = item.Badge,
        IsDiscountBadge = item.IsDiscountBadge,
        Stock = item.Stock,
        IsActive = item.IsActive,
        ExcludeFromMinCart = item.ExcludeFromMinCart
    };
}
