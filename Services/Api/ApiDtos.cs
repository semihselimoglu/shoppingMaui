namespace ShoppingMaui.Services.Api;

internal class AuthRequest
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public bool Remember { get; set; }
}

internal class RegisterRequest
{
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

internal class ProfileRequest
{
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
}

internal class AuthResponse
{
    public string Token { get; set; } = string.Empty;
    public UserDto User { get; set; } = new();
}

internal class UserDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsAdmin { get; set; }
    public bool IsCourier { get; set; }
    public int? SelectedAddressId { get; set; }
}

internal class CourierDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

internal class CourierRequest
{
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

internal class ProductDto
{
    public string Id { get; set; } = string.Empty;
    public int? CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public decimal? OriginalPrice { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public string? Badge { get; set; }
    public bool IsDiscountBadge { get; set; }
    public int Stock { get; set; }
    public bool IsActive { get; set; } = true;
    public bool ExcludeFromMinCart { get; set; }
}

internal class CategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public string IconKey { get; set; } = "category";
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public int ProductCount { get; set; }
}

internal class BannerDto
{
    public string Eyebrow { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
}

internal class SettingsDto
{
    public decimal DeliveryFee { get; set; }
    public decimal MinCartAmount { get; set; }
    public int OpenMinutes { get; set; }
    public int CloseMinutes { get; set; }
}

internal class AddressDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
}

internal class AddressRequest
{
    public int? Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
}

internal class CartItemDto
{
    public string ProductId { get; set; } = string.Empty;
    public int Quantity { get; set; }
}

internal class CartDto
{
    public List<CartItemDto> Items { get; set; } = [];
}

internal class PlaceOrderRequest
{
    public string Note { get; set; } = string.Empty;
    public int PaymentMethod { get; set; }
    public string AddressTitle { get; set; } = string.Empty;
    public string AddressDetail { get; set; } = string.Empty;
    public decimal Discount { get; set; }
    public List<CartItemDto> Lines { get; set; } = [];
}

internal class OrderLineDto
{
    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal Price { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
}

internal class OrderDto
{
    public string Number { get; set; } = string.Empty;
    public int UserId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string Note { get; set; } = string.Empty;
    public int PaymentMethod { get; set; }
    public string AddressTitle { get; set; } = string.Empty;
    public string AddressDetail { get; set; } = string.Empty;
    public string CancelReason { get; set; } = string.Empty;
    public decimal Subtotal { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal Discount { get; set; }
    public decimal Total { get; set; }
    public double Progress { get; set; }
    public int Status { get; set; }
    public int? CourierId { get; set; }
    public string CourierName { get; set; } = string.Empty;
    public string FailReason { get; set; } = string.Empty;
    public List<OrderLineDto> Items { get; set; } = [];
}

internal class StatusRequest
{
    public int Status { get; set; }
    public string? Reason { get; set; }
}

internal class DispatchRequest
{
    public int CourierId { get; set; }
}

internal class ActiveRequest
{
    public bool IsActive { get; set; }
}

internal class ErrorDto
{
    public string Message { get; set; } = string.Empty;
}
