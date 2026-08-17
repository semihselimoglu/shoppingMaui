namespace ShoppingMaui.Data;

public class ProductEntity
{
    public string Id { get; set; } = string.Empty;
    public int? CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public decimal? OriginalPrice { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public string? Badge { get; set; }
    public bool IsDiscountBadge { get; set; }
    public bool IsCampaign { get; set; }
    public bool IsFrequent { get; set; }
    public bool IsFavorite { get; set; }
    public int Stock { get; set; }
    public bool IsActive { get; set; } = true;
    public bool ExcludeFromMinCart { get; set; }
}
