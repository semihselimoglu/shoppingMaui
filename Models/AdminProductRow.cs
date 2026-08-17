using CommunityToolkit.Mvvm.ComponentModel;

namespace ShoppingMaui.Models;

public partial class AdminProductRow : ObservableObject
{
    public string Id { get; init; } = string.Empty;
    public int? CategoryId { get; init; }
    public string CategoryName { get; init; } = "Kategori yok";
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string Sku { get; init; } = string.Empty;
    public string Unit { get; init; } = "Adet";
    public decimal Price { get; init; }
    public decimal? OriginalPrice { get; init; }
    public string ImageUrl { get; init; } = string.Empty;
    public int Stock { get; init; }
    public bool ExcludeFromMinCart { get; init; }

    [ObservableProperty]
    public partial bool IsActive { get; set; } = true;

    public string PriceText => $"₺{Price:0.00}";
    public string? OriginalPriceText => OriginalPrice is { } original ? $"₺{original:0.00}" : null;
    public bool HasDiscount => OriginalPrice is { } original && original > Price;
    public bool HasImage => !string.IsNullOrWhiteSpace(ImageUrl);
    public string SkuText => string.IsNullOrWhiteSpace(Sku) ? "SKU yok" : $"SKU: {Sku}";
    public string StockText => $"{Stock} {Unit}".Trim();
    public bool IsLowStock => Stock > 0 && Stock <= 5;
    public bool IsOutOfStock => Stock <= 0;
    public Color StockColor => IsLowStock || IsOutOfStock
        ? Color.FromArgb("#AC3509")
        : Color.FromArgb("#1A1C1C");
    public Color PriceColor => HasDiscount
        ? Color.FromArgb("#AC3509")
        : Color.FromArgb("#1A1C1C");

    public static AdminProductRow From(Product product) => new()
    {
        Id = product.Id,
        CategoryId = product.CategoryId,
        CategoryName = string.IsNullOrWhiteSpace(product.CategoryName) ? "Kategori yok" : product.CategoryName,
        Name = product.Name,
        Description = product.Description,
        Sku = product.Sku,
        Unit = string.IsNullOrWhiteSpace(product.Unit) ? "Adet" : product.Unit,
        Price = product.Price,
        OriginalPrice = product.OriginalPrice,
        ImageUrl = product.ImageUrl,
        Stock = product.Stock,
        ExcludeFromMinCart = product.ExcludeFromMinCart,
        IsActive = product.IsActive
    };
}
