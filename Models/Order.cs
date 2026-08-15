namespace ShoppingMaui.Models;

public enum OrderStatus
{
    Preparing,
    OnTheWay,
    Delivered,
    Cancelled
}

public class Order
{
    public string Number { get; init; } = string.Empty;
    public string DateText { get; init; } = string.Empty;
    public string Summary { get; init; } = string.Empty;
    public string Note { get; init; } = string.Empty;
    public string CancelReason { get; init; } = string.Empty;
    public decimal Subtotal { get; init; }
    public decimal DeliveryFee { get; init; }
    public decimal Discount { get; init; }
    public decimal Total { get; init; }
    public double Progress { get; init; }
    public OrderStatus Status { get; init; }
    public IReadOnlyList<OrderLine> Items { get; init; } = [];

    public string TotalText => $"₺{Total:0.00}";
    public string SubtotalText => $"₺{Subtotal:0.00}";
    public string DeliveryFeeText => $"₺{DeliveryFee:0.00}";
    public string DiscountText => $"-₺{Discount:0.00}";
    public bool HasNote => !string.IsNullOrWhiteSpace(Note);
    public bool HasCancelReason => !string.IsNullOrWhiteSpace(CancelReason);
    public bool HasDiscount => Discount > 0;
    public bool IsActive => Status is OrderStatus.Preparing or OrderStatus.OnTheWay;
    public bool CanCancel => Status is OrderStatus.Preparing;

    public string StatusLabel => Status switch
    {
        OrderStatus.OnTheWay => "Yolda",
        OrderStatus.Preparing => "Hazırlanıyor",
        OrderStatus.Delivered => "Teslim Edildi",
        OrderStatus.Cancelled => "İptal",
        _ => string.Empty
    };
}
