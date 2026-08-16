namespace ShoppingMaui.Data;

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
