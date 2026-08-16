namespace ShoppingMaui.Data;

public class UserEntity
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public bool IsAdmin { get; set; }
    public bool IsCourier { get; set; }
    public int? SelectedAddressId { get; set; }
}
