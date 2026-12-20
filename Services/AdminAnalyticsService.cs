using System.Globalization;
using ShoppingMaui.Models;
using ShoppingMaui.Services.Api;

namespace ShoppingMaui.Services;

public class AdminAnalyticsService
{
    private readonly MarketApi _api;

    public AdminAnalyticsService(MarketApi api) => _api = api;

    public AdminDashboardSummary GetDashboard()
    {
        var dto = _api.Get<AdminDashboardDto>("api/admin/dashboard");
        if (dto is null)
            return new AdminDashboardSummary();

        var culture = new CultureInfo("tr-TR");
        return new AdminDashboardSummary
        {
            TodayRevenue = dto.TodayRevenue,
            TotalRevenue = dto.TotalRevenue,
            TodayOrderCount = dto.TodayOrderCount,
            ActiveOrderCount = dto.ActiveOrderCount,
            DeliveredOrderCount = dto.DeliveredOrderCount,
            CancelledOrderCount = dto.CancelledOrderCount,
            CustomerCount = dto.CustomerCount,
            LowStockCount = dto.LowStockCount,
            OutOfStockCount = dto.OutOfStockCount,
            ActiveProductCount = dto.ActiveProductCount,
            RecentOrders = dto.RecentOrders.Select(item => new AdminRecentOrderItem
            {
                Number = item.Number,
                CustomerName = string.IsNullOrWhiteSpace(item.CustomerName) ? "Müşteri" : item.CustomerName,
                DateText = item.CreatedAt.ToString("d MMM, HH:mm", culture),
                StatusLabel = StatusLabel((OrderStatus)item.Status),
                Total = item.Total
            }).ToList(),
            LowStockProducts = dto.LowStockProducts.Select(MapProduct).ToList()
        };
    }

    public IReadOnlyList<AdminCustomerSummary> GetCustomers() =>
        (_api.Get<List<AdminCustomerDto>>("api/admin/customers") ?? [])
            .Select(item => new AdminCustomerSummary
            {
                Id = item.Id,
                FullName = item.FullName,
                Phone = item.Phone,
                Email = item.Email,
                OrderCount = item.OrderCount,
                TotalSpent = item.TotalSpent,
                LastOrderAt = item.LastOrderAt
            })
            .ToList();

    public AdminReportSummary GetReport(int days)
    {
        var dto = _api.Get<AdminReportDto>($"api/admin/reports?days={days}");
        if (dto is null)
            return new AdminReportSummary { Days = days };

        return new AdminReportSummary
        {
            Days = dto.Days,
            Revenue = dto.Revenue,
            OrderCount = dto.OrderCount,
            DeliveredCount = dto.DeliveredCount,
            CancelledCount = dto.CancelledCount,
            FailedCount = dto.FailedCount,
            AverageOrderValue = dto.AverageOrderValue,
            TopProducts = dto.TopProducts.Select(item => new AdminTopProduct
            {
                Name = item.Name,
                Quantity = item.Quantity,
                Revenue = item.Revenue
            }).ToList()
        };
    }

    public Product? UpdateStock(string productId, int stock)
    {
        var dto = _api.Post<ProductDto>($"api/catalog/products/{Uri.EscapeDataString(productId)}/stock", new StockUpdateRequest
        {
            Stock = Math.Max(0, stock)
        });
        return dto is null ? null : MapProduct(dto);
    }

    private Product MapProduct(ProductDto item) => new()
    {
        Id = item.Id,
        CategoryId = item.CategoryId,
        CategoryName = item.CategoryName,
        Name = item.Name,
        Description = item.Description,
        Sku = item.Sku,
        Unit = item.Unit,
        Price = item.Price,
        OriginalPrice = item.OriginalPrice,
        ImageUrl = _api.MediaUrl(item.ImageUrl),
        Badge = item.Badge,
        IsDiscountBadge = item.IsDiscountBadge,
        Stock = item.Stock,
        IsActive = item.IsActive,
        ExcludeFromMinCart = item.ExcludeFromMinCart
    };

    private static string StatusLabel(OrderStatus status) => status switch
    {
        OrderStatus.New => "Yeni",
        OrderStatus.Preparing => "Hazırlanıyor",
        OrderStatus.OnTheWay => "Yolda",
        OrderStatus.Delivered => "Teslim",
        OrderStatus.DeliveryFailed => "Teslim edilemedi",
        OrderStatus.Cancelled => "İptal",
        _ => string.Empty
    };
}
