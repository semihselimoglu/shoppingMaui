namespace ShoppingMaui.Data;

public class FavoriteEntity
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string ProductId { get; set; } = string.Empty;
}
