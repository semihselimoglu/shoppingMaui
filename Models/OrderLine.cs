namespace ShoppingMaui.Models;

public class OrderLine
{
    public string ProductId { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public int Quantity { get; init; } = 1;
    public decimal Price { get; init; }
    public string ImageUrl { get; init; } = string.Empty;

    public string PriceText => $"₺{Price:0.00}";
    public string QuantityText => $"{Quantity} adet";
    public string QuantityPriceText => $"{Quantity} adet x {PriceText}";
    public string LineTotalText => $"₺{Price * Quantity:0.00}";
}
