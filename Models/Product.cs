namespace ShoppingMaui.Models;

public class Product
{
    public string Id { get; init; } = string.Empty;
    public int? CategoryId { get; init; }
    public string CategoryName { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string Sku { get; init; } = string.Empty;
    public string Unit { get; init; } = string.Empty;
    public decimal Price { get; init; }
    public decimal? OriginalPrice { get; init; }
    public string ImageUrl { get; init; } = string.Empty;
    public string? Badge { get; init; }
    public bool IsDiscountBadge { get; init; }
    public int Stock { get; init; }
    public bool IsActive { get; init; } = true;
    public bool ExcludeFromMinCart { get; init; }

    public string PriceText => $"₺{Price:0.00}";
    public string? OriginalPriceText => OriginalPrice is { } original ? $"₺{original:0.00}" : null;
    public bool HasBadge => !string.IsNullOrWhiteSpace(Badge);
    public bool HasDiscount => OriginalPrice is { } original && original > Price;
    public bool HasImage => !string.IsNullOrWhiteSpace(ImageUrl);
    public string SkuText => string.IsNullOrWhiteSpace(Sku) ? string.Empty : $"SKU: {Sku}";
    public bool HasSku => !string.IsNullOrWhiteSpace(Sku);
    public string StockText => $"{Stock} {Unit}".Trim();
    public bool IsLowStock => Stock > 0 && Stock <= 5;
    public bool IsOutOfStock => Stock <= 0;
    public Color StockColor => IsLowStock || IsOutOfStock
        ? Color.FromArgb("#AC3509")
        : Color.FromArgb("#1A1C1C");
}
