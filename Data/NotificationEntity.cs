using ShoppingMaui.Models;

namespace ShoppingMaui.Data;

public class NotificationEntity
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public NotificationKind Kind { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string TimeText { get; set; } = string.Empty;
    public string? OrderNumber { get; set; }
    public bool IsRead { get; set; }
}
