namespace ShoppingMaui.Data;

public class CartLineEntity
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string ProductId { get; set; } = string.Empty;
    public int Quantity { get; set; }
}
