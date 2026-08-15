using Microsoft.EntityFrameworkCore;
using ShoppingMaui.Data;
using ShoppingMaui.Models;

namespace ShoppingMaui.Services;

public class SqliteCatalogService : ICatalogService
{
    private readonly IDbContextFactory<AppDbContext> _dbFactory;

    public SqliteCatalogService(IDbContextFactory<AppDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
        using var db = _dbFactory.CreateDbContext();
        DbInitializer.EnsureCreated(db);
    }

    public PromoBanner GetBanner() => new()
    {
        Eyebrow = "Mahalle Market",
        Title = "Taze ürünler kapına gelsin",
        ImageUrl = string.Empty
    };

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

    public IReadOnlyList<Product> GetProductsByCategory(int categoryId)
    {
        using var db = _dbFactory.CreateDbContext();
        return db.Products
            .AsNoTracking()
            .Where(item => item.CategoryId == categoryId)
            .ToList()
            .Select(ToProduct)
            .ToList();
    }

    public IReadOnlyList<Product> SearchProducts(string query)
    {
        var term = query.Trim();
        if (term.Length == 0)
            return [];

        using var db = _dbFactory.CreateDbContext();
        return db.Products
            .AsNoTracking()
            .ToList()
            .Where(item =>
                item.Name.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
                item.Unit.Contains(term, StringComparison.CurrentCultureIgnoreCase))
            .Select(ToProduct)
            .ToList();
    }

    public Product? GetProduct(string id)
    {
        using var db = _dbFactory.CreateDbContext();
        var item = db.Products.AsNoTracking().FirstOrDefault(product => product.Id == id);
        return item is null ? null : ToProduct(item);
    }

    public IReadOnlyList<Product> GetCampaignProducts()
    {
        using var db = _dbFactory.CreateDbContext();
        return db.Products
            .AsNoTracking()
            .Where(item => item.IsCampaign)
            .ToList()
            .Select(ToProduct)
            .ToList();
    }

    public IReadOnlyList<Category> GetCategories()
    {
        using var db = _dbFactory.CreateDbContext();
        return db.Categories
            .AsNoTracking()
            .ToList()
            .Select(item => new Category
            {
                Id = item.Id,
                Name = item.Name,
                ImageUrl = item.ImageUrl
            })
            .ToList();
    }

    public IReadOnlyList<Product> GetFrequentProducts()
    {
        using var db = _dbFactory.CreateDbContext();
        return db.Products
            .AsNoTracking()
            .Where(item => item.IsFrequent)
            .ToList()
            .Select(ToProduct)
            .ToList();
    }

    public IReadOnlyList<Product> GetFavoriteProducts()
    {
        using var db = _dbFactory.CreateDbContext();
        return db.Products
            .AsNoTracking()
            .Where(item => item.IsFavorite)
            .ToList()
            .Select(ToProduct)
            .ToList();
    }

    private static Product ToProduct(ProductEntity item) => new()
    {
        Id = item.Id,
        Name = item.Name,
        Unit = item.Unit,
        Price = item.Price,
        OriginalPrice = item.OriginalPrice,
        ImageUrl = item.ImageUrl,
        Badge = item.Badge,
        IsDiscountBadge = item.IsDiscountBadge
    };
}
