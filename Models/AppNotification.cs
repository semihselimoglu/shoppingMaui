using CommunityToolkit.Mvvm.ComponentModel;

namespace ShoppingMaui.Models;

public enum NotificationKind
{
    OrderPreparing,
    OrderOnTheWay,
    OrderCancelled,
    Campaign,
    OrderReceived,
    OrderDelivered,
    OrderDeliveryFailed
}

public partial class AppNotification : ObservableObject
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public NotificationKind Kind { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public string TimeText { get; init; } = string.Empty;
    public string? OrderNumber { get; init; }

    [ObservableProperty]
    public partial bool IsRead { get; set; }

    public bool HasOrder => !string.IsNullOrWhiteSpace(OrderNumber);
}
