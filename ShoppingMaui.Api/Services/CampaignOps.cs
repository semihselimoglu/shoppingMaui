using Microsoft.EntityFrameworkCore;
using ShoppingMaui.Api.Data;

namespace ShoppingMaui.Api.Services;

public static class CampaignOps
{
    public const int ScopeAll = 0;
    public const int ScopeCategories = 1;
    public const int ScopeProducts = 2;
    public const int ScopeCoupon = 3;

    public static void EnsureCurrent(AppDbContext db)
    {
        var campaigns = db.DiscountCampaigns
            .Include(item => item.Targets)
            .Include(item => item.Snapshots)
            .ToList();

        var dirty = false;
        foreach (var campaign in campaigns)
        {
            if (!ShouldApply(campaign) && campaign.IsApplied)
            {
                Revert(db, campaign);
                dirty = true;
            }
        }

        foreach (var campaign in campaigns)
        {
            if (campaign.Scope == ScopeCoupon)
                continue;

            if (ShouldApply(campaign) && !campaign.IsApplied)
            {
                Apply(db, campaign);
                dirty = true;
            }
        }

        if (dirty)
            db.SaveChanges();
    }

    public static DiscountCampaignEntity? FindActiveCoupon(AppDbContext db, string? code)
    {
        var normalized = NormalizeCoupon(code);
        if (normalized.Length == 0)
            return null;

        var now = DateTime.Now;
        return db.DiscountCampaigns
            .AsNoTracking()
            .FirstOrDefault(item =>
                item.Scope == ScopeCoupon
                && item.IsActive
                && item.CouponCode == normalized
                && item.StartAt <= now
                && (item.EndAt == null || item.EndAt >= now));
    }

    public static bool ShouldApply(DiscountCampaignEntity campaign)
    {
        if (!campaign.IsActive)
            return false;

        var now = DateTime.Now;
        if (campaign.StartAt > now)
            return false;
        return campaign.EndAt is not DateTime end || end >= now;
    }

    public static void Apply(AppDbContext db, DiscountCampaignEntity campaign)
    {
        var locked = db.DiscountCampaignSnapshots
            .Where(item => item.CampaignId != campaign.Id)
            .Select(item => item.ProductId)
            .ToHashSet();

        var products = ResolveProducts(db, campaign)
            .Where(item => !locked.Contains(item.Id))
            .ToList();

        foreach (var product in products)
        {
            var basePrice = product.OriginalPrice is > 0 ? product.OriginalPrice.Value : product.Price;
            var sale = decimal.Round(basePrice * (100 - campaign.Percent) / 100m, 2);
            if (sale <= 0 || sale >= basePrice)
                continue;

            campaign.Snapshots.Add(new DiscountCampaignSnapshotEntity
            {
                ProductId = product.Id,
                PreviousPrice = product.Price,
                PreviousOriginalPrice = product.OriginalPrice,
                PreviousIsCampaign = product.IsCampaign,
                PreviousIsDiscountBadge = product.IsDiscountBadge,
                PreviousBadge = product.Badge
            });

            product.OriginalPrice = basePrice;
            product.Price = sale;
            product.IsCampaign = true;
            product.IsDiscountBadge = true;
            product.Badge = $"%{(int)campaign.Percent}";
        }

        campaign.IsApplied = campaign.Snapshots.Count > 0;
    }

    public static void Revert(AppDbContext db, DiscountCampaignEntity campaign)
    {
        foreach (var snapshot in campaign.Snapshots.ToList())
        {
            var product = db.Products.FirstOrDefault(item => item.Id == snapshot.ProductId);
            if (product is not null)
            {
                product.Price = snapshot.PreviousPrice;
                product.OriginalPrice = snapshot.PreviousOriginalPrice;
                product.IsCampaign = snapshot.PreviousIsCampaign;
                product.IsDiscountBadge = snapshot.PreviousIsDiscountBadge;
                product.Badge = snapshot.PreviousBadge;
            }

            db.DiscountCampaignSnapshots.Remove(snapshot);
        }

        campaign.Snapshots.Clear();
        campaign.IsApplied = false;
    }

    public static string NormalizeCoupon(string? value) =>
        new string((value ?? string.Empty).Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();

    private static List<ProductEntity> ResolveProducts(AppDbContext db, DiscountCampaignEntity campaign)
    {
        var query = db.Products.Where(item => item.IsActive);
        return campaign.Scope switch
        {
            ScopeCategories => query
                .Where(item => item.CategoryId != null && campaign.Targets.Select(target => target.CategoryId).Contains(item.CategoryId))
                .ToList(),
            ScopeProducts => query
                .Where(item => campaign.Targets.Select(target => target.ProductId).Contains(item.Id))
                .ToList(),
            ScopeCoupon => [],
            _ => query.ToList()
        };
    }
}
