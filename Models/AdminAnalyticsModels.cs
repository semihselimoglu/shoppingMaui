using System.Globalization;

namespace ShoppingMaui.Models;

public class AdminCustomerSummary
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int OrderCount { get; set; }
    public decimal TotalSpent { get; set; }
    public DateTime? LastOrderAt { get; set; }

    public string TotalSpentText => $"₺{TotalSpent:N2}";
    public string OrderCountText => $"{OrderCount} sipariş";
    public string LastOrderText => LastOrderAt is DateTime dt
        ? $"Son sipariş: {dt.ToString("d MMM yyyy", new CultureInfo("tr-TR"))}"
        : "Henüz sipariş yok";
}

public class AdminTopProduct
{
    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal Revenue { get; set; }

    public string QuantityText => $"{Quantity} adet";
    public string RevenueText => $"₺{Revenue:N2}";
}

public class AdminDashboardSummary
{
    public decimal TodayRevenue { get; set; }
    public decimal TotalRevenue { get; set; }
    public int TodayOrderCount { get; set; }
    public int ActiveOrderCount { get; set; }
    public int DeliveredOrderCount { get; set; }
    public int CancelledOrderCount { get; set; }
    public int CustomerCount { get; set; }
    public int LowStockCount { get; set; }
    public int OutOfStockCount { get; set; }
    public int ActiveProductCount { get; set; }
    public List<AdminRecentOrderItem> RecentOrders { get; set; } = [];
    public List<Product> LowStockProducts { get; set; } = [];
}

public class AdminRecentOrderItem
{
    public string Number { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string DateText { get; set; } = string.Empty;
    public string StatusLabel { get; set; } = string.Empty;
    public decimal Total { get; set; }

    public string DisplayNumber => $"#{Number}";
    public string TotalText => $"₺{Total:N2}";
}

public class AdminReportSummary
{
    public int Days { get; set; } = 30;
    public decimal Revenue { get; set; }
    public int OrderCount { get; set; }
    public int DeliveredCount { get; set; }
    public int CancelledCount { get; set; }
    public int FailedCount { get; set; }
    public decimal AverageOrderValue { get; set; }
    public List<AdminTopProduct> TopProducts { get; set; } = [];
}
