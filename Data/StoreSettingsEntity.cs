namespace ShoppingMaui.Data;

public class StoreSettingsEntity
{
    public int Id { get; set; } = 1;
    public decimal DeliveryFee { get; set; } = 29m;
    public decimal MinCartAmount { get; set; }
    public int OpenMinutes { get; set; } = 8 * 60;
    public int CloseMinutes { get; set; } = 22 * 60;
}
