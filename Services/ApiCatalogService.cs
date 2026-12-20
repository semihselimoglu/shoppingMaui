using ShoppingMaui.Models;
using ShoppingMaui.Services.Api;

namespace ShoppingMaui.Services;

public class ApiCatalogService : ICatalogService
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromSeconds(20);

    private readonly MarketApi _api;
    private readonly object _gate = new();
    private readonly Dictionary<string, Product> _products = new(StringComparer.Ordinal);
    private PromoBanner? _banner;
    private DateTime _bannerAt;
    private IReadOnlyList<Category>? _categories;
    private DateTime _categoriesAt;
    private IReadOnlyList<Product>? _campaigns;
    private DateTime _campaignsAt;
    private IReadOnlyList<Product>? _frequent;
    private DateTime _frequentAt;

    public ApiCatalogService(MarketApi api) => _api = api;

    public PromoBanner GetBanner()
    {
        lock (_gate)
        {
            if (_banner is not null && DateTime.UtcNow - _bannerAt < CacheTtl)
                return _banner;
        }

        var row = _api.Get<BannerDto>("api/catalog/banner");
        var banner = new PromoBanner
        {
            Eyebrow = string.IsNullOrWhiteSpace(row?.Eyebrow) || row.Eyebrow == "Mahalle Market"
                ? "Sanal Market"
                : row.Eyebrow,
            Title = row?.Title ?? "Taze ürünler kapında",
            ImageUrl = _api.MediaUrl(row?.ImageUrl)
        };

        lock (_gate)
        {
            _banner = banner;
            _bannerAt = DateTime.UtcNow;
        }

        return banner;
    }

    public IReadOnlyList<CategoryChip> GetChips()
    {
        var chips = new List<CategoryChip>
        {
            new()
            {
                Id = "kampanya",
                Name = "Kampanyalar",
                IsCampaigns = true,
                IsSelected = true
            }
        };

        foreach (var category in GetCategories())
        {
            chips.Add(new CategoryChip
            {
                Id = category.Id.ToString(),
                Name = category.Name,
                CategoryId = category.Id
            });
        }

        return chips;
    }

    public IReadOnlyList<Product> GetCampaignProducts()
    {
        lock (_gate)
        {
            if (_campaigns is not null && DateTime.UtcNow - _campaignsAt < CacheTtl)
                return _campaigns;
        }

        var items = MapProducts(_api.Get<List<ProductDto>>("api/catalog/products?campaigns=true"));
        lock (_gate)
        {
            _campaigns = items;
            _campaignsAt = DateTime.UtcNow;
        }

        return items;
    }

    public IReadOnlyList<Category> GetCategories()
    {
        lock (_gate)
        {
            if (_categories is not null && DateTime.UtcNow - _categoriesAt < CacheTtl)
                return _categories;
        }

        var items = MapCategories(_api.Get<List<CategoryDto>>("api/catalog/categories"));
        lock (_gate)
        {
            _categories = items;
            _categoriesAt = DateTime.UtcNow;
        }

        return items;
    }

    public IReadOnlyList<Category> GetAllCategories() =>
        MapCategories(_api.Get<List<CategoryDto>>("api/catalog/categories/all"));

    public Category SaveCategory(Category category)
    {
        var saved = _api.Post<CategoryDto>("api/catalog/categories", new CategoryDto
        {
            Id = category.Id,
            Name = category.Name,
            ImageUrl = category.ImageUrl,
            IconKey = category.IconKey,
            SortOrder = category.SortOrder,
            IsActive = category.IsActive
        });
        Invalidate();
        return saved is null ? category : MapCategory(saved);
    }

    public void DeleteCategory(int id)
    {
        _api.Delete($"api/catalog/categories/{id}");
        Invalidate();
    }

    public void SetCategoryActive(int id, bool isActive)
    {
        _api.Post($"api/catalog/categories/{id}/active", new ActiveRequest { IsActive = isActive });
        Invalidate();
    }

    public void MoveCategory(int id, int direction)
    {
        _api.Post($"api/catalog/categories/{id}/move/{direction}");
        Invalidate();
    }

    public IReadOnlyList<Product> GetFrequentProducts()
    {
        lock (_gate)
        {
            if (_frequent is not null && DateTime.UtcNow - _frequentAt < CacheTtl)
                return _frequent;
        }

        var items = MapProducts(_api.Get<List<ProductDto>>("api/catalog/products?frequent=true"));
        lock (_gate)
        {
            _frequent = items;
            _frequentAt = DateTime.UtcNow;
        }

        return items;
    }

    public IReadOnlyList<Product> GetFavoriteProducts() => [];

    public IReadOnlyList<Product> GetProductsByCategory(int categoryId) =>
        MapProducts(_api.Get<List<ProductDto>>($"api/catalog/products?categoryId={categoryId}"));

    public IReadOnlyList<Product> SearchProducts(string query)
    {
        var term = query.Trim();
        if (term.Length == 0)
            return [];

        return MapProducts(_api.Get<List<ProductDto>>($"api/catalog/products?q={Uri.EscapeDataString(term)}"));
    }

    public IReadOnlyList<Product> GetAllProducts() =>
        MapProducts(_api.Get<List<ProductDto>>("api/catalog/products/all"));

    public Product? GetProduct(string id)
    {
        lock (_gate)
        {
            if (_products.TryGetValue(id, out var cached))
                return cached;
        }

        var row = _api.Get<ProductDto>($"api/catalog/products/{Uri.EscapeDataString(id)}");
        return row is null ? null : Remember(MapProduct(row));
    }

    public void SaveProduct(Product product)
    {
        _api.Post("api/catalog/products", new ProductDto
        {
            Id = product.Id,
            CategoryId = product.CategoryId,
            Name = product.Name,
            Description = product.Description,
            Sku = product.Sku,
            Unit = product.Unit,
            Price = product.Price,
            OriginalPrice = product.OriginalPrice,
            ImageUrl = product.ImageUrl,
            Stock = product.Stock,
            IsActive = product.IsActive,
            ExcludeFromMinCart = product.ExcludeFromMinCart
        });
        Invalidate();
    }

    public void DeleteProduct(string id)
    {
        _api.Delete($"api/catalog/products/{Uri.EscapeDataString(id)}");
        Invalidate();
    }

    public void SetProductActive(string id, bool isActive)
    {
        _api.Post($"api/catalog/products/{Uri.EscapeDataString(id)}/active", new ActiveRequest { IsActive = isActive });
        Invalidate();
    }

    public void Invalidate()
    {
        lock (_gate)
        {
            _banner = null;
            _categories = null;
            _campaigns = null;
            _frequent = null;
            _products.Clear();
        }
    }

    private IReadOnlyList<Product> MapProducts(List<ProductDto>? rows) =>
        rows?.Select(item => Remember(MapProduct(item))).ToList() ?? [];

    private IReadOnlyList<Category> MapCategories(List<CategoryDto>? rows) =>
        rows?.Select(MapCategory).ToList() ?? [];

    private Product Remember(Product product)
    {
        lock (_gate)
            _products[product.Id] = product;
        return product;
    }

    private Product MapProduct(ProductDto item) => new()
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
        ImageUrl = _api.MediaUrl(item.ImageUrl),
        Badge = item.Badge,
        IsDiscountBadge = item.IsDiscountBadge,
        Stock = item.Stock,
        IsActive = item.IsActive,
        ExcludeFromMinCart = item.ExcludeFromMinCart
    };

    private Category MapCategory(CategoryDto item) => new()
    {
        Id = item.Id,
        Name = item.Name,
        ImageUrl = _api.MediaUrl(item.ImageUrl),
        IconKey = item.IconKey,
        SortOrder = item.SortOrder,
        IsActive = item.IsActive,
        ProductCount = item.ProductCount
    };
}
