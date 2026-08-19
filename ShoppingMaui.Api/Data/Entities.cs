namespace ShoppingMaui.Api.Data;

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

public class AddressEntity
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
}

public class CategoryEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public string IconKey { get; set; } = "category";
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

public class ProductEntity
{
    public string Id { get; set; } = string.Empty;
    public int? CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public decimal? OriginalPrice { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public string? Badge { get; set; }
    public bool IsDiscountBadge { get; set; }
    public bool IsCampaign { get; set; }
    public bool IsFrequent { get; set; }
    public bool IsFavorite { get; set; }
    public int Stock { get; set; }
    public bool IsActive { get; set; } = true;
    public bool ExcludeFromMinCart { get; set; }
}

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

public class OrderLineEntity
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public string ProductId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal Price { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
}

public class CartLineEntity
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string ProductId { get; set; } = string.Empty;
    public int Quantity { get; set; }
}

public class FavoriteEntity
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string ProductId { get; set; } = string.Empty;
}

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

public class DiscountCampaignEntity
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal Percent { get; set; }
    public int Scope { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime? EndAt { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsApplied { get; set; }
    public string CouponCode { get; set; } = string.Empty;
    public List<DiscountCampaignTargetEntity> Targets { get; set; } = [];
    public List<DiscountCampaignSnapshotEntity> Snapshots { get; set; } = [];
}

public class DiscountCampaignTargetEntity
{
    public int Id { get; set; }
    public int CampaignId { get; set; }
    public int? CategoryId { get; set; }
    public string? ProductId { get; set; }
}

public class DiscountCampaignSnapshotEntity
{
    public int Id { get; set; }
    public int CampaignId { get; set; }
    public string ProductId { get; set; } = string.Empty;
    public decimal PreviousPrice { get; set; }
    public decimal? PreviousOriginalPrice { get; set; }
    public bool PreviousIsCampaign { get; set; }
    public bool PreviousIsDiscountBadge { get; set; }
    public string? PreviousBadge { get; set; }
}

public class HomeBannerEntity
{
    public int Id { get; set; }
    public string Eyebrow { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

public class BroadcastEntity
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }
}

public class StoreSettingsEntity
{
    public int Id { get; set; } = 1;
    public decimal DeliveryFee { get; set; } = 29m;
    public decimal MinCartAmount { get; set; }
    public int OpenMinutes { get; set; } = 8 * 60;
    public int CloseMinutes { get; set; } = 22 * 60;
}
