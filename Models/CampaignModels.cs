using CommunityToolkit.Mvvm.ComponentModel;

namespace ShoppingMaui.Models;

public class DiscountCampaign
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public decimal Percent { get; init; }
    public DiscountScope Scope { get; init; }
    public DateTime StartAt { get; init; }
    public DateTime? EndAt { get; init; }
    public bool IsActive { get; init; }
    public bool IsApplied { get; init; }
    public string CouponCode { get; init; } = string.Empty;
    public IReadOnlyList<int> CategoryIds { get; init; } = [];
    public IReadOnlyList<string> ProductIds { get; init; } = [];

    public string PercentText => $"%{Percent:0}";
    public string ScopeLabel => Scope switch
    {
        DiscountScope.All => "Tüm mağaza",
        DiscountScope.Categories => CategoryIds.Count == 1 ? "1 kategori" : $"{CategoryIds.Count} kategori",
        DiscountScope.Products => ProductIds.Count == 1 ? "1 ürün" : $"{ProductIds.Count} ürün",
        DiscountScope.Coupon => string.IsNullOrWhiteSpace(CouponCode) ? "Kupon" : $"Kupon · {CouponCode}",
        _ => string.Empty
    };

    public string DateText
    {
        get
        {
            var start = StartAt.ToString("d MMM", new System.Globalization.CultureInfo("tr-TR"));
            return EndAt is DateTime end
                ? $"{start} – {end.ToString("d MMM", new System.Globalization.CultureInfo("tr-TR"))}"
                : $"{start} – süresiz";
        }
    }

    public string StatusKey
    {
        get
        {
            if (!IsActive)
                return "inactive";
            var now = DateTime.Now;
            if (StartAt > now)
                return "planned";
            if (EndAt is DateTime end && end < now)
                return "expired";
            return "active";
        }
    }

    public string StatusLabel => StatusKey switch
    {
        "active" => "Aktif",
        "planned" => "Planlandı",
        "expired" => "Süresi doldu",
        _ => "Pasif"
    };

    public Color StatusBadgeBackground => StatusKey switch
    {
        "active" => Color.FromArgb("#ACF4A4"),
        "planned" => Color.FromArgb("#FFDBD0"),
        "expired" => Color.FromArgb("#E6E9E0"),
        _ => Color.FromArgb("#E6E9E0")
    };

    public Color StatusBadgeTextColor => StatusKey switch
    {
        "active" => Color.FromArgb("#00450D"),
        "planned" => Color.FromArgb("#AC3509"),
        "expired" => Color.FromArgb("#41493E"),
        _ => Color.FromArgb("#41493E")
    };
}

public class HomeBanner
{
    public int Id { get; init; }
    public string Eyebrow { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string ImageUrl { get; init; } = string.Empty;
    public bool IsActive { get; init; }

    public string StatusLabel => IsActive ? "Aktif" : "Taslak";
    public bool HasImage => !string.IsNullOrWhiteSpace(ImageUrl);
}

public class BroadcastMessage
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public DateTime SentAt { get; init; }

    public string SentText => SentAt.ToString("d MMMM yyyy, HH:mm", new System.Globalization.CultureInfo("tr-TR"));
}

public partial class CampaignPickItem : ObservableObject
{
    public string Key { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;

    [ObservableProperty]
    public partial bool IsPicked { get; set; }
}
