using ShoppingMaui.Models;
using ShoppingMaui.Services.Api;

namespace ShoppingMaui.Services;

public class CampaignService
{
    private readonly MarketApi _api;

    public CampaignService(MarketApi api) => _api = api;

    public void EnsureCurrent()
    {
        // Handled server-side when querying campaigns or shop products.
    }

    public IReadOnlyList<DiscountCampaign> GetDiscounts() =>
        (_api.Get<List<DiscountCampaignDto>>("api/campaigns") ?? [])
            .Select(MapDiscount)
            .ToList();

    public bool TrySaveDiscount(
        DiscountCampaign draft,
        IReadOnlyList<int> categoryIds,
        IReadOnlyList<string> productIds,
        out string error)
    {
        error = string.Empty;
        var saved = _api.Post<DiscountCampaignDto>("api/campaigns", new DiscountCampaignDto
        {
            Id = draft.Id,
            Title = draft.Title,
            Percent = draft.Percent,
            Scope = (int)draft.Scope,
            StartAt = draft.StartAt,
            EndAt = draft.EndAt,
            IsActive = draft.IsActive,
            CouponCode = draft.CouponCode,
            CategoryIds = categoryIds.Distinct().ToList(),
            ProductIds = productIds.Distinct().ToList()
        });

        if (saved is null)
        {
            error = string.IsNullOrWhiteSpace(_api.LastError) ? "Kampanya kaydedilemedi." : _api.LastError;
            return false;
        }

        return true;
    }

    public void DeleteDiscount(int id) =>
        _api.Delete($"api/campaigns/{id}");

    public IReadOnlyList<HomeBanner> GetBanners() =>
        (_api.Get<List<HomeBannerDto>>("api/banners") ?? [])
            .Select(item => new HomeBanner
            {
                Id = item.Id,
                Eyebrow = item.Eyebrow,
                Title = item.Title,
                ImageUrl = _api.MediaUrl(item.ImageUrl),
                IsActive = item.IsActive
            })
            .ToList();

    public PromoBanner GetActiveBanner()
    {
        var active = _api.Get<BannerDto>("api/catalog/banner");
        return new PromoBanner
        {
            Eyebrow = string.IsNullOrWhiteSpace(active?.Eyebrow) || active.Eyebrow == "Mahalle Market"
                ? "Sanal Market"
                : active.Eyebrow,
            Title = active?.Title ?? "Taze ürünler kapına gelsin",
            ImageUrl = _api.MediaUrl(active?.ImageUrl)
        };
    }

    public bool TrySaveBanner(HomeBanner draft, out string error)
    {
        error = string.Empty;
        var saved = _api.Post<HomeBannerDto>("api/banners", new HomeBannerDto
        {
            Id = draft.Id,
            Eyebrow = draft.Eyebrow,
            Title = draft.Title,
            ImageUrl = draft.ImageUrl,
            IsActive = draft.IsActive
        });

        if (saved is null)
        {
            error = string.IsNullOrWhiteSpace(_api.LastError) ? "Banner kaydedilemedi." : _api.LastError;
            return false;
        }

        return true;
    }

    public void DeleteBanner(int id) =>
        _api.Delete($"api/banners/{id}");

    public void ActivateBanner(int id) =>
        _api.Post($"api/banners/{id}/activate");

    public IReadOnlyList<BroadcastMessage> GetBroadcasts() =>
        (_api.Get<List<BroadcastDto>>("api/broadcasts") ?? [])
            .Select(item => new BroadcastMessage
            {
                Id = item.Id,
                Title = item.Title,
                Message = item.Message,
                SentAt = item.SentAt
            })
            .ToList();

    public bool TryAddBroadcast(string title, string message, out string error)
    {
        error = string.Empty;
        var saved = _api.Post<BroadcastDto>("api/broadcasts", new BroadcastRequest
        {
            Title = title,
            Message = message
        });

        if (saved is null)
        {
            error = string.IsNullOrWhiteSpace(_api.LastError) ? "Duyuru kaydedilemedi." : _api.LastError;
            return false;
        }

        return true;
    }

    public DiscountCampaign? FindActiveCoupon(string code)
    {
        var normalized = NormalizeCoupon(code);
        if (normalized.Length == 0)
            return null;

        var dto = _api.Get<DiscountCampaignDto>($"api/campaigns/coupon/{Uri.EscapeDataString(normalized)}");
        return dto is null ? null : MapDiscount(dto);
    }

    public static string NormalizeCoupon(string? value) =>
        new string((value ?? string.Empty).Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();

    private static DiscountCampaign MapDiscount(DiscountCampaignDto entity) => new()
    {
        Id = entity.Id,
        Title = entity.Title,
        Percent = entity.Percent,
        Scope = (DiscountScope)entity.Scope,
        StartAt = entity.StartAt,
        EndAt = entity.EndAt,
        IsActive = entity.IsActive,
        IsApplied = entity.IsApplied,
        CouponCode = entity.CouponCode,
        CategoryIds = entity.CategoryIds,
        ProductIds = entity.ProductIds
    };
}
