using ShoppingMaui.Models;
using ShoppingMaui.Services.Api;

namespace ShoppingMaui.Services;

public class ApiCatalogService : ICatalogService
{
    private readonly MarketApi _api;

    public ApiCatalogService(MarketApi api) => _api = api;

    public PromoBanner GetBanner()
    {
        var row = _api.Get<BannerDto>("api/catalog/banner");
        return new PromoBanner
        {
            Eyebrow = row?.Eyebrow ?? "Mahalle Market",
            Title = row?.Title ?? "Taze ürünler kapında",
            ImageUrl = row?.ImageUrl ?? string.Empty
        };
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

    public IReadOnlyList<Product> GetCampaignProducts() =>
        MapProducts(_api.Get<List<ProductDto>>("api/catalog/products?campaigns=true"));

    public IReadOnlyList<Category> GetCategories() =>
        MapCategories(_api.Get<List<CategoryDto>>("api/catalog/categories"));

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
        return saved is null ? category : MapCategory(saved);
    }

    public void DeleteCategory(int id) => _api.Delete($"api/catalog/categories/{id}");

    public void SetCategoryActive(int id, bool isActive) =>
        _api.Post($"api/catalog/categories/{id}/active", new ActiveRequest { IsActive = isActive });

    public void MoveCategory(int id, int direction) =>
        _api.Post($"api/catalog/categories/{id}/move/{direction}");

    public IReadOnlyList<Product> GetFrequentProducts() =>
        MapProducts(_api.Get<List<ProductDto>>("api/catalog/products?frequent=true"));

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
        var row = _api.Get<ProductDto>($"api/catalog/products/{Uri.EscapeDataString(id)}");
        return row is null ? null : MapProduct(row);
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
    }

    public void DeleteProduct(string id) =>
        _api.Delete($"api/catalog/products/{Uri.EscapeDataString(id)}");

    public void SetProductActive(string id, bool isActive) =>
        _api.Post($"api/catalog/products/{Uri.EscapeDataString(id)}/active", new ActiveRequest { IsActive = isActive });

    private static IReadOnlyList<Product> MapProducts(List<ProductDto>? rows) =>
        rows?.Select(MapProduct).ToList() ?? [];

    private static IReadOnlyList<Category> MapCategories(List<CategoryDto>? rows) =>
        rows?.Select(MapCategory).ToList() ?? [];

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

    private static Category MapCategory(CategoryDto item) => new()
    {
        Id = item.Id,
        Name = item.Name,
        ImageUrl = item.ImageUrl,
        IconKey = item.IconKey,
        SortOrder = item.SortOrder,
        IsActive = item.IsActive,
        ProductCount = item.ProductCount
    };
}
