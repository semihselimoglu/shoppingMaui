namespace ShoppingMaui.Api.Data;

public enum OrderStatus
{
    Preparing,
    OnTheWay,
    Delivered,
    Cancelled,
    New,
    DeliveryFailed
}

public enum PaymentMethod
{
    PosOnDelivery,
    Cash
}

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
