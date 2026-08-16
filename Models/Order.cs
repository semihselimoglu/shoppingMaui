namespace ShoppingMaui.Models;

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

public class Order
{
    public string Number { get; init; } = string.Empty;
    public int UserId { get; init; }
    public string CustomerName { get; init; } = string.Empty;
    public string CustomerPhone { get; init; } = string.Empty;
    public string DateText { get; init; } = string.Empty;
    public string TimeText { get; init; } = string.Empty;
    public string Summary { get; init; } = string.Empty;
    public string Note { get; init; } = string.Empty;
    public PaymentMethod PaymentMethod { get; init; } = PaymentMethod.Cash;
    public string AddressTitle { get; init; } = string.Empty;
    public string AddressDetail { get; init; } = string.Empty;
    public string CancelReason { get; init; } = string.Empty;
    public decimal Subtotal { get; init; }
    public decimal DeliveryFee { get; init; }
    public decimal Discount { get; init; }
    public decimal Total { get; init; }
    public double Progress { get; init; }
    public OrderStatus Status { get; init; }
    public int? CourierId { get; init; }
    public string CourierName { get; init; } = string.Empty;
    public string FailReason { get; init; } = string.Empty;
    public IReadOnlyList<OrderLine> Items { get; init; } = [];

    public string DisplayNumber => $"#{Number}";
    public string DrawerTitle => $"Sipariş #{Number}";
    public string TotalText => $"₺{Total:0.00}";
    public string SubtotalText => $"₺{Subtotal:0.00}";
    public string DeliveryFeeText => $"₺{DeliveryFee:0.00}";
    public string DiscountText => $"-₺{Discount:0.00}";
    public bool HasNote => !string.IsNullOrWhiteSpace(Note);
    public bool HasAddress => !string.IsNullOrWhiteSpace(AddressDetail);
    public string AddressText => string.IsNullOrWhiteSpace(AddressTitle)
        ? AddressDetail
        : $"{AddressTitle} • {AddressDetail}";
    public bool HasCancelReason => !string.IsNullOrWhiteSpace(CancelReason);
    public bool HasFailReason => !string.IsNullOrWhiteSpace(FailReason);
    public bool HasCourier => !string.IsNullOrWhiteSpace(CourierName);
    public string CourierLabel => HasCourier ? $"Kurye: {CourierName}" : "Kurye atanmadı";
    public bool HasDiscount => Discount > 0;
    public bool IsCancelled => Status is OrderStatus.Cancelled;
    public bool IsActive => Status is OrderStatus.New or OrderStatus.Preparing or OrderStatus.OnTheWay or OrderStatus.DeliveryFailed;
    public bool CanCancel => Status is OrderStatus.New or OrderStatus.Preparing;
    public int ItemCount => Items.Sum(item => item.Quantity);
    public string ItemCountText => $"{ItemCount} Ürün";
    public string ContentsTitle => $"Sipariş İçeriği ({ItemCount} Ürün)";
    public bool CanMarkPreparing => Status is OrderStatus.New;
    public bool CanDispatch => Status is OrderStatus.New or OrderStatus.Preparing or OrderStatus.DeliveryFailed;
    public bool CanMarkDelivered => Status is OrderStatus.OnTheWay;
    public bool CanAdminCancel => Status is not OrderStatus.Delivered and not OrderStatus.Cancelled;
    public bool CanCourierComplete => Status is OrderStatus.OnTheWay;

    public string StatusLabel => Status switch
    {
        OrderStatus.New => "Yeni",
        OrderStatus.OnTheWay => "Yolda",
        OrderStatus.Preparing => "Hazırlanıyor",
        OrderStatus.Delivered => "Teslim Edildi",
        OrderStatus.Cancelled => "İptal",
        OrderStatus.DeliveryFailed => "Teslim edilemedi",
        _ => string.Empty
    };

    public string AdminStatusLabel => Status switch
    {
        OrderStatus.New => "YENİ",
        OrderStatus.Preparing => "HAZIRLANIYOR",
        OrderStatus.OnTheWay => "YOLDA",
        OrderStatus.Delivered => "TESLİM EDİLDİ",
        OrderStatus.Cancelled => "İPTAL EDİLDİ",
        OrderStatus.DeliveryFailed => "TESLİM EDİLEMEDİ",
        _ => string.Empty
    };

    public string DrawerStatusLabel => Status switch
    {
        OrderStatus.New => "YENİ SİPARİŞ",
        _ => AdminStatusLabel
    };

    public Color StatusBadgeBackground => Status switch
    {
        OrderStatus.New => Color.FromArgb("#FFDBD0"),
        OrderStatus.Preparing => Color.FromArgb("#FFD9E2"),
        OrderStatus.OnTheWay => Color.FromArgb("#ACF4A4"),
        OrderStatus.Delivered => Color.FromArgb("#E6E9E0"),
        OrderStatus.Cancelled => Color.FromArgb("#FFDAD6"),
        OrderStatus.DeliveryFailed => Color.FromArgb("#FFB59F"),
        _ => Colors.Transparent
    };

    public Color StatusBadgeTextColor => Status switch
    {
        OrderStatus.New => Color.FromArgb("#AC3509"),
        OrderStatus.Preparing => Color.FromArgb("#6B1D3D"),
        OrderStatus.OnTheWay => Color.FromArgb("#00450D"),
        OrderStatus.Delivered => Color.FromArgb("#2A6B2C"),
        OrderStatus.Cancelled => Color.FromArgb("#BA1A1A"),
        OrderStatus.DeliveryFailed => Color.FromArgb("#852400"),
        _ => Colors.Black
    };

    public string PaymentLabel => PaymentMethod switch
    {
        PaymentMethod.PosOnDelivery => "Kapıda POS",
        PaymentMethod.Cash => "Nakit",
        _ => string.Empty
    };

    public string PaymentIcon => PaymentMethod switch
    {
        PaymentMethod.PosOnDelivery => Helpers.MaterialIcons.CreditCard,
        PaymentMethod.Cash => Helpers.MaterialIcons.Payments,
        _ => Helpers.MaterialIcons.Payments
    };

    public string PaymentHint => PaymentMethod switch
    {
        PaymentMethod.PosOnDelivery => "Kapıda POS ile tahsil edilecek",
        PaymentMethod.Cash => "Nakit olarak tahsil edilecek",
        _ => string.Empty
    };
}
