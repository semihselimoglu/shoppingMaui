namespace ShoppingMaui.Models;

public class Product
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Unit { get; init; } = string.Empty;
    public decimal Price { get; init; }
    public decimal? OriginalPrice { get; init; }
    public string ImageUrl { get; init; } = string.Empty;
    public string? Badge { get; init; }
    public bool IsDiscountBadge { get; init; }

    public string PriceText => $"₺{Price:0.00}";
    public string? OriginalPriceText => OriginalPrice is { } original ? $"₺{original:0.00}" : null;
    public bool HasBadge => !string.IsNullOrWhiteSpace(Badge);
    public bool HasDiscount => OriginalPrice.HasValue;
}
