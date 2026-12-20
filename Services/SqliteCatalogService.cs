using Microsoft.EntityFrameworkCore;
using ShoppingMaui.Data;
using ShoppingMaui.Models;

namespace ShoppingMaui.Services;

public class SqliteCatalogService : ICatalogService
{
    private readonly IDbContextFactory<AppDbContext> _dbFactory;
    private readonly CampaignService _campaigns;

    public SqliteCatalogService(IDbContextFactory<AppDbContext> dbFactory, CampaignService campaigns)
    {
        _dbFactory = dbFactory;
        _campaigns = campaigns;
        using var db = _dbFactory.CreateDbContext();
        DbInitializer.EnsureCreated(db);
    }

    public PromoBanner GetBanner()
    {
        _campaigns.EnsureCurrent();
        return _campaigns.GetActiveBanner();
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

    public IReadOnlyList<Product> GetProductsByCategory(int categoryId)
    {
        _campaigns.EnsureCurrent();
        using var db = _dbFactory.CreateDbContext();
        return db.Products
            .AsNoTracking()
            .Where(item => item.IsActive && item.Stock > 0 && item.CategoryId == categoryId)
            .ToList()
            .Select(item => ToProduct(item, CategoryName(db, item.CategoryId)))
            .ToList();
    }

    public IReadOnlyList<Product> SearchProducts(string query)
    {
        _campaigns.EnsureCurrent();
        var term = query.Trim();
        if (term.Length == 0)
            return [];

        using var db = _dbFactory.CreateDbContext();
        return db.Products
            .AsNoTracking()
            .Where(item => item.IsActive && item.Stock > 0)
            .ToList()
            .Where(item =>
                item.Name.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
                item.Unit.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
                item.Sku.Contains(term, StringComparison.CurrentCultureIgnoreCase))
            .Select(item => ToProduct(item, CategoryName(db, item.CategoryId)))
            .ToList();
    }

    public Product? GetProduct(string id)
    {
        _campaigns.EnsureCurrent();
        using var db = _dbFactory.CreateDbContext();
        var item = db.Products.AsNoTracking().FirstOrDefault(product => product.Id == id);
        return item is null ? null : ToProduct(item, CategoryName(db, item.CategoryId));
    }

    public IReadOnlyList<Product> GetAllProducts()
    {
        _campaigns.EnsureCurrent();
        using var db = _dbFactory.CreateDbContext();
        var names = db.Categories.AsNoTracking().ToDictionary(item => item.Id, item => item.Name);
        return db.Products
            .AsNoTracking()
            .ToList()
            .OrderBy(item => item.Name)
            .Select(item => ToProduct(item, item.CategoryId is int id && names.TryGetValue(id, out var name) ? name : string.Empty))
            .ToList();
    }

    public void SaveProduct(Product product)
    {
        using var db = _dbFactory.CreateDbContext();
        var entity = db.Products.FirstOrDefault(item => item.Id == product.Id);
        var isNew = entity is null;
        entity ??= new ProductEntity { Id = product.Id };

        entity.CategoryId = product.CategoryId is > 0 ? product.CategoryId : null;
        entity.Name = product.Name.Trim();
        entity.Description = product.Description.Trim();
        entity.Sku = product.Sku.Trim();
        entity.Unit = string.IsNullOrWhiteSpace(product.Unit) ? "Adet" : product.Unit.Trim();
        entity.Price = product.Price;
        entity.OriginalPrice = product.OriginalPrice is > 0 ? product.OriginalPrice : null;
        entity.ImageUrl = product.ImageUrl.Trim();
        entity.Stock = Math.Max(0, product.Stock);
        entity.ExcludeFromMinCart = product.ExcludeFromMinCart;
        entity.IsActive = entity.Stock <= 0 ? false : product.IsActive;
        entity.IsDiscountBadge = entity.OriginalPrice is { } original && original > entity.Price;
        entity.Badge = entity.IsDiscountBadge && entity.OriginalPrice is { } old && old > 0
            ? $"%{(int)Math.Round((1 - entity.Price / old) * 100)}"
            : null;

        if (isNew)
            db.Products.Add(entity);

        db.SaveChanges();
    }

    public void DeleteProduct(string id)
    {
        using var db = _dbFactory.CreateDbContext();
        var entity = db.Products.FirstOrDefault(item => item.Id == id);
        if (entity is null)
            return;

        db.Products.Remove(entity);
        db.SaveChanges();
    }

    public void Invalidate()
    {
    }

    public void SetProductActive(string id, bool isActive)
    {
        using var db = _dbFactory.CreateDbContext();
        var entity = db.Products.FirstOrDefault(item => item.Id == id);
        if (entity is null)
            return;

        if (isActive && entity.Stock <= 0)
            return;

        entity.IsActive = isActive;
        db.SaveChanges();
    }

    public IReadOnlyList<Product> GetCampaignProducts()
    {
        _campaigns.EnsureCurrent();
        using var db = _dbFactory.CreateDbContext();
        return db.Products
            .AsNoTracking()
            .Where(item => item.IsActive && item.Stock > 0 && item.IsCampaign)
            .ToList()
            .Select(item => ToProduct(item, CategoryName(db, item.CategoryId)))
            .ToList();
    }

    public IReadOnlyList<Category> GetCategories()
    {
        using var db = _dbFactory.CreateDbContext();
        return db.Categories
            .AsNoTracking()
            .Where(item => item.IsActive)
            .OrderBy(item => item.SortOrder)
            .ThenBy(item => item.Name)
            .ToList()
            .Select(ToCategory)
            .ToList();
    }

    public IReadOnlyList<Category> GetAllCategories()
    {
        using var db = _dbFactory.CreateDbContext();
        var counts = db.Products
            .AsNoTracking()
            .GroupBy(item => item.CategoryId)
            .Select(group => new { group.Key, Count = group.Count() })
            .ToList()
            .Where(item => item.Key is int)
            .ToDictionary(item => item.Key!.Value, item => item.Count);

        return db.Categories
            .AsNoTracking()
            .OrderBy(item => item.SortOrder)
            .ThenBy(item => item.Name)
            .ToList()
            .Select(item => ToCategory(item, counts.GetValueOrDefault(item.Id)))
            .ToList();
    }

    public Category SaveCategory(Category category)
    {
        using var db = _dbFactory.CreateDbContext();
        var entity = category.Id > 0
            ? db.Categories.FirstOrDefault(item => item.Id == category.Id)
            : null;
        var isNew = entity is null;
        entity ??= new CategoryEntity();

        entity.Name = category.Name.Trim();
        entity.ImageUrl = category.ImageUrl.Trim();
        entity.IconKey = string.IsNullOrWhiteSpace(category.IconKey) ? "category" : category.IconKey;
        entity.IsActive = category.IsActive;
        if (isNew)
        {
            entity.SortOrder = db.Categories.Any()
                ? db.Categories.Max(item => item.SortOrder) + 1
                : 1;
            db.Categories.Add(entity);
        }
        else if (category.SortOrder > 0)
        {
            entity.SortOrder = category.SortOrder;
        }

        db.SaveChanges();
        return ToCategory(entity, db.Products.Count(item => item.CategoryId == entity.Id));
    }

    public void DeleteCategory(int id)
    {
        using var db = _dbFactory.CreateDbContext();
        var entity = db.Categories.FirstOrDefault(item => item.Id == id);
        if (entity is null)
            return;

        db.Categories.Remove(entity);
        db.SaveChanges();
    }

    public void SetCategoryActive(int id, bool isActive)
    {
        using var db = _dbFactory.CreateDbContext();
        var entity = db.Categories.FirstOrDefault(item => item.Id == id);
        if (entity is null)
            return;

        entity.IsActive = isActive;
        db.SaveChanges();
    }

    public void MoveCategory(int id, int direction)
    {
        if (direction is not 1 and not -1)
            return;

        using var db = _dbFactory.CreateDbContext();
        var rows = db.Categories.OrderBy(item => item.SortOrder).ThenBy(item => item.Name).ToList();
        var index = rows.FindIndex(item => item.Id == id);
        var swap = index + direction;
        if (index < 0 || swap < 0 || swap >= rows.Count)
            return;

        (rows[index].SortOrder, rows[swap].SortOrder) = (rows[swap].SortOrder, rows[index].SortOrder);
        if (rows[index].SortOrder == rows[swap].SortOrder)
        {
            rows[index].SortOrder = index + 1;
            rows[swap].SortOrder = swap + 1;
        }

        db.SaveChanges();
    }

    public IReadOnlyList<Product> GetFrequentProducts()
    {
        using var db = _dbFactory.CreateDbContext();
        return db.Products
            .AsNoTracking()
            .Where(item => item.IsActive && item.Stock > 0 && item.IsFrequent)
            .ToList()
            .Select(item => ToProduct(item, CategoryName(db, item.CategoryId)))
            .ToList();
    }

    public IReadOnlyList<Product> GetFavoriteProducts()
    {
        using var db = _dbFactory.CreateDbContext();
        return db.Products
            .AsNoTracking()
            .Where(item => item.IsActive && item.Stock > 0 && item.IsFavorite)
            .ToList()
            .Select(item => ToProduct(item, CategoryName(db, item.CategoryId)))
            .ToList();
    }

    private static string CategoryName(AppDbContext db, int? categoryId)
    {
        if (categoryId is not int id)
            return string.Empty;

        return db.Categories.AsNoTracking().FirstOrDefault(item => item.Id == id)?.Name ?? string.Empty;
    }

    private static Product ToProduct(ProductEntity item, string categoryName) => new()
    {
        Id = item.Id,
        CategoryId = item.CategoryId,
        CategoryName = categoryName,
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

    private static Category ToCategory(CategoryEntity item, int productCount = 0) => new()
    {
        Id = item.Id,
        Name = item.Name,
        ImageUrl = item.ImageUrl,
        IconKey = item.IconKey,
        SortOrder = item.SortOrder,
        IsActive = item.IsActive,
        ProductCount = productCount
    };
}
