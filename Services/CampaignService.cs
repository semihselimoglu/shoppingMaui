using Microsoft.EntityFrameworkCore;
using ShoppingMaui.Data;
using ShoppingMaui.Models;

namespace ShoppingMaui.Services;

public class CampaignService
{
    private readonly IDbContextFactory<AppDbContext> _dbFactory;

    public CampaignService(IDbContextFactory<AppDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
        using var db = _dbFactory.CreateDbContext();
        DbInitializer.EnsureCreated(db);
    }

    public void EnsureCurrent()
    {
        using var db = _dbFactory.CreateDbContext();
        var campaigns = db.DiscountCampaigns
            .Include(item => item.Targets)
            .Include(item => item.Snapshots)
            .ToList();

        foreach (var campaign in campaigns)
        {
            if (!ShouldApply(campaign) && campaign.IsApplied)
                Revert(db, campaign);
        }

        foreach (var campaign in campaigns)
        {
            if (campaign.Scope == (int)DiscountScope.Coupon)
                continue;

            if (ShouldApply(campaign) && !campaign.IsApplied)
                Apply(db, campaign);
        }

        db.SaveChanges();
    }

    public IReadOnlyList<DiscountCampaign> GetDiscounts()
    {
        EnsureCurrent();
        using var db = _dbFactory.CreateDbContext();
        return db.DiscountCampaigns
            .AsNoTracking()
            .Include(item => item.Targets)
            .OrderByDescending(item => item.Id)
            .ToList()
            .Select(MapDiscount)
            .ToList();
    }

    public bool TrySaveDiscount(
        DiscountCampaign draft,
        IReadOnlyList<int> categoryIds,
        IReadOnlyList<string> productIds,
        out string error)
    {
        error = string.Empty;
        var title = draft.Title.Trim();
        if (title.Length == 0)
        {
            error = "Kampanya başlığını yazın.";
            return false;
        }

        if (draft.Percent is < 1 or > 90)
        {
            error = "İndirim oranı 1 ile 90 arasında olmalı.";
            return false;
        }

        if (draft.Scope is DiscountScope.Categories && categoryIds.Count == 0)
        {
            error = "En az bir kategori seçin.";
            return false;
        }

        if (draft.Scope is DiscountScope.Products && productIds.Count == 0)
        {
            error = "En az bir ürün seçin.";
            return false;
        }

        if (draft.Scope is DiscountScope.Coupon)
        {
            var code = NormalizeCoupon(draft.CouponCode);
            if (code.Length < 4)
            {
                error = "Kupon kodu en az 4 karakter olmalı.";
                return false;
            }

            if (code.Any(ch => !char.IsLetterOrDigit(ch)))
            {
                error = "Kupon kodu yalnızca harf ve rakam içermeli.";
                return false;
            }
        }

        if (draft.EndAt is DateTime end && end.Date < draft.StartAt.Date)
        {
            error = "Bitiş tarihi başlangıçtan önce olamaz.";
            return false;
        }

        using var db = _dbFactory.CreateDbContext();
        if (draft.Scope is DiscountScope.Coupon)
        {
            var code = NormalizeCoupon(draft.CouponCode);
            var taken = db.DiscountCampaigns.Any(item =>
                item.Id != draft.Id
                && item.Scope == (int)DiscountScope.Coupon
                && item.CouponCode == code);
            if (taken)
            {
                error = "Bu kupon kodu zaten kullanılıyor.";
                return false;
            }
        }

        var entity = draft.Id > 0
            ? db.DiscountCampaigns
                .Include(item => item.Targets)
                .Include(item => item.Snapshots)
                .FirstOrDefault(item => item.Id == draft.Id)
            : null;
        var isNew = entity is null;
        entity ??= new DiscountCampaignEntity();

        if (entity.IsApplied)
            Revert(db, entity);

        entity.Title = title;
        entity.Percent = decimal.Round(draft.Percent, 0);
        entity.Scope = (int)draft.Scope;
        entity.StartAt = draft.StartAt.Date;
        entity.EndAt = draft.EndAt?.Date.AddDays(1).AddTicks(-1);
        entity.IsActive = draft.IsActive;
        entity.CouponCode = draft.Scope is DiscountScope.Coupon ? NormalizeCoupon(draft.CouponCode) : string.Empty;

        entity.Targets.Clear();
        if (draft.Scope is DiscountScope.Categories)
        {
            foreach (var id in categoryIds.Distinct())
                entity.Targets.Add(new DiscountCampaignTargetEntity { CategoryId = id });
        }
        else if (draft.Scope is DiscountScope.Products)
        {
            foreach (var id in productIds.Distinct())
                entity.Targets.Add(new DiscountCampaignTargetEntity { ProductId = id });
        }

        if (isNew)
            db.DiscountCampaigns.Add(entity);

        db.SaveChanges();

        if (ShouldApply(entity) && entity.Scope != (int)DiscountScope.Coupon)
        {
            db.Entry(entity).Collection(item => item.Targets).Load();
            Apply(db, entity);
            db.SaveChanges();
        }

        return true;
    }

    public void DeleteDiscount(int id)
    {
        using var db = _dbFactory.CreateDbContext();
        var entity = db.DiscountCampaigns
            .Include(item => item.Targets)
            .Include(item => item.Snapshots)
            .FirstOrDefault(item => item.Id == id);
        if (entity is null)
            return;

        if (entity.IsApplied)
            Revert(db, entity);

        db.DiscountCampaigns.Remove(entity);
        db.SaveChanges();
    }

    public IReadOnlyList<HomeBanner> GetBanners()
    {
        using var db = _dbFactory.CreateDbContext();
        return db.HomeBanners
            .AsNoTracking()
            .OrderByDescending(item => item.IsActive)
            .ThenByDescending(item => item.Id)
            .Select(item => new HomeBanner
            {
                Id = item.Id,
                Eyebrow = item.Eyebrow,
                Title = item.Title,
                ImageUrl = item.ImageUrl,
                IsActive = item.IsActive
            })
            .ToList();
    }

    public PromoBanner GetActiveBanner()
    {
        using var db = _dbFactory.CreateDbContext();
        var active = db.HomeBanners.AsNoTracking().FirstOrDefault(item => item.IsActive);
        if (active is null)
        {
            return new PromoBanner
            {
                Eyebrow = "Mahalle Market",
                Title = "Taze ürünler kapına gelsin",
                ImageUrl = string.Empty
            };
        }

        return new PromoBanner
        {
            Eyebrow = active.Eyebrow,
            Title = active.Title,
            ImageUrl = active.ImageUrl
        };
    }

    public bool TrySaveBanner(HomeBanner draft, out string error)
    {
        error = string.Empty;
        var title = draft.Title.Trim();
        var eyebrow = draft.Eyebrow.Trim();
        if (title.Length == 0 || eyebrow.Length == 0)
        {
            error = "Üst yazı ve başlığı yazın.";
            return false;
        }

        using var db = _dbFactory.CreateDbContext();
        var entity = draft.Id > 0
            ? db.HomeBanners.FirstOrDefault(item => item.Id == draft.Id)
            : null;
        var isNew = entity is null;
        entity ??= new HomeBannerEntity();
        entity.Eyebrow = eyebrow;
        entity.Title = title;
        entity.ImageUrl = draft.ImageUrl.Trim();
        entity.IsActive = draft.IsActive;

        if (isNew)
            db.HomeBanners.Add(entity);

        db.SaveChanges();

        if (entity.IsActive)
            ActivateBanner(db, entity.Id);

        return true;
    }

    public void DeleteBanner(int id)
    {
        using var db = _dbFactory.CreateDbContext();
        var entity = db.HomeBanners.FirstOrDefault(item => item.Id == id);
        if (entity is null)
            return;

        db.HomeBanners.Remove(entity);
        db.SaveChanges();
    }

    public void ActivateBanner(int id)
    {
        using var db = _dbFactory.CreateDbContext();
        ActivateBanner(db, id);
    }

    public IReadOnlyList<BroadcastMessage> GetBroadcasts()
    {
        using var db = _dbFactory.CreateDbContext();
        return db.Broadcasts
            .AsNoTracking()
            .OrderByDescending(item => item.Id)
            .Select(item => new BroadcastMessage
            {
                Id = item.Id,
                Title = item.Title,
                Message = item.Message,
                SentAt = item.SentAt
            })
            .ToList();
    }

    public bool TryAddBroadcast(string title, string message, out string error)
    {
        error = string.Empty;
        title = title.Trim();
        message = message.Trim();
        if (title.Length == 0 || message.Length == 0)
        {
            error = "Başlık ve metni yazın.";
            return false;
        }

        using var db = _dbFactory.CreateDbContext();
        db.Broadcasts.Add(new BroadcastEntity
        {
            Title = title,
            Message = message,
            SentAt = DateTime.Now
        });
        db.SaveChanges();
        return true;
    }

    private static bool ShouldApply(DiscountCampaignEntity campaign)
    {
        if (!campaign.IsActive)
            return false;

        var now = DateTime.Now;
        if (campaign.StartAt > now)
            return false;
        return campaign.EndAt is not DateTime end || end >= now;
    }

    private static void Apply(AppDbContext db, DiscountCampaignEntity campaign)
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

    private static void Revert(AppDbContext db, DiscountCampaignEntity campaign)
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

    private static List<ProductEntity> ResolveProducts(AppDbContext db, DiscountCampaignEntity campaign)
    {
        var scope = (DiscountScope)campaign.Scope;
        var query = db.Products.Where(item => item.IsActive);
        return scope switch
        {
            DiscountScope.Categories => query
                .Where(item => item.CategoryId != null && campaign.Targets.Select(target => target.CategoryId).Contains(item.CategoryId))
                .ToList(),
            DiscountScope.Products => query
                .Where(item => campaign.Targets.Select(target => target.ProductId).Contains(item.Id))
                .ToList(),
            DiscountScope.Coupon => [],
            _ => query.ToList()
        };
    }

    public DiscountCampaign? FindActiveCoupon(string code)
    {
        var normalized = NormalizeCoupon(code);
        if (normalized.Length == 0)
            return null;

        EnsureCurrent();
        return GetDiscounts().FirstOrDefault(item =>
            item.Scope is DiscountScope.Coupon
            && item.StatusKey == "active"
            && item.CouponCode == normalized);
    }

    public static string NormalizeCoupon(string? value) =>
        new string((value ?? string.Empty).Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();

    private static void ActivateBanner(AppDbContext db, int id)
    {
        foreach (var banner in db.HomeBanners)
            banner.IsActive = banner.Id == id;
        db.SaveChanges();
    }

    private static DiscountCampaign MapDiscount(DiscountCampaignEntity entity) => new()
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
        CategoryIds = entity.Targets.Where(item => item.CategoryId is int).Select(item => item.CategoryId!.Value).ToList(),
        ProductIds = entity.Targets.Where(item => !string.IsNullOrWhiteSpace(item.ProductId)).Select(item => item.ProductId!).ToList()
    };
}
