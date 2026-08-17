using ShoppingMaui.Models;

namespace ShoppingMaui.Data;

public class OrderEntity
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Number { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string Note { get; set; } = string.Empty;
    public PaymentMethod PaymentMethod { get; set; }
    public string AddressTitle { get; set; } = string.Empty;
    public string AddressDetail { get; set; } = string.Empty;
    public string CancelReason { get; set; } = string.Empty;
    public decimal Subtotal { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal Discount { get; set; }
    public decimal Total { get; set; }
    public double Progress { get; set; }
    public OrderStatus Status { get; set; }
    public int? CourierId { get; set; }
    public string CourierName { get; set; } = string.Empty;
    public string FailReason { get; set; } = string.Empty;
    public bool StockHeld { get; set; }
    public List<OrderLineEntity> Lines { get; set; } = [];
}
