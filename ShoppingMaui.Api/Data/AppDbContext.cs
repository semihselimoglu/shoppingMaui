using Microsoft.EntityFrameworkCore;

namespace ShoppingMaui.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<CategoryEntity> Categories => Set<CategoryEntity>();
    public DbSet<ProductEntity> Products => Set<ProductEntity>();
    public DbSet<UserEntity> Users => Set<UserEntity>();
    public DbSet<AddressEntity> Addresses => Set<AddressEntity>();
    public DbSet<OrderEntity> Orders => Set<OrderEntity>();
    public DbSet<OrderLineEntity> OrderLines => Set<OrderLineEntity>();
    public DbSet<CartLineEntity> CartLines => Set<CartLineEntity>();
    public DbSet<FavoriteEntity> Favorites => Set<FavoriteEntity>();
    public DbSet<NotificationEntity> Notifications => Set<NotificationEntity>();
    public DbSet<DiscountCampaignEntity> DiscountCampaigns => Set<DiscountCampaignEntity>();
    public DbSet<DiscountCampaignTargetEntity> DiscountCampaignTargets => Set<DiscountCampaignTargetEntity>();
    public DbSet<DiscountCampaignSnapshotEntity> DiscountCampaignSnapshots => Set<DiscountCampaignSnapshotEntity>();
    public DbSet<HomeBannerEntity> HomeBanners => Set<HomeBannerEntity>();
    public DbSet<BroadcastEntity> Broadcasts => Set<BroadcastEntity>();
    public DbSet<StoreSettingsEntity> StoreSettings => Set<StoreSettingsEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CategoryEntity>(entity =>
        {
            entity.ToTable("Categories");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).ValueGeneratedOnAdd();
        });
        modelBuilder.Entity<ProductEntity>(entity =>
        {
            entity.ToTable("Products");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Price).HasPrecision(18, 2);
            entity.Property(item => item.OriginalPrice).HasPrecision(18, 2);
            entity.HasOne<CategoryEntity>()
                .WithMany()
                .HasForeignKey(item => item.CategoryId)
                .OnDelete(DeleteBehavior.SetNull);
        });
        modelBuilder.Entity<UserEntity>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).ValueGeneratedOnAdd();
            entity.HasIndex(item => item.Email);
            entity.HasIndex(item => item.Phone);
        });
        modelBuilder.Entity<AddressEntity>(entity =>
        {
            entity.ToTable("Addresses");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).ValueGeneratedOnAdd();
        });
        modelBuilder.Entity<OrderEntity>(entity =>
        {
            entity.ToTable("Orders");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).ValueGeneratedOnAdd();
            entity.Property(item => item.Subtotal).HasPrecision(18, 2);
            entity.Property(item => item.DeliveryFee).HasPrecision(18, 2);
            entity.Property(item => item.Discount).HasPrecision(18, 2);
            entity.Property(item => item.Total).HasPrecision(18, 2);
            entity.HasIndex(item => item.Number).IsUnique();
            entity.HasMany(item => item.Lines)
                .WithOne()
                .HasForeignKey(item => item.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<OrderLineEntity>(entity =>
        {
            entity.ToTable("OrderLines");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).ValueGeneratedOnAdd();
            entity.Property(item => item.Price).HasPrecision(18, 2);
        });
        modelBuilder.Entity<CartLineEntity>(entity =>
        {
            entity.ToTable("CartLines");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).ValueGeneratedOnAdd();
        });
        modelBuilder.Entity<FavoriteEntity>(entity =>
        {
            entity.ToTable("Favorites");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).ValueGeneratedOnAdd();
        });
        modelBuilder.Entity<NotificationEntity>(entity =>
        {
            entity.ToTable("Notifications");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).ValueGeneratedOnAdd();
        });
        modelBuilder.Entity<DiscountCampaignEntity>(entity =>
        {
            entity.ToTable("DiscountCampaigns");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).ValueGeneratedOnAdd();
            entity.Property(item => item.Percent).HasPrecision(18, 2);
            entity.HasMany(item => item.Targets)
                .WithOne()
                .HasForeignKey(item => item.CampaignId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(item => item.Snapshots)
                .WithOne()
                .HasForeignKey(item => item.CampaignId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<DiscountCampaignTargetEntity>(entity =>
        {
            entity.ToTable("DiscountCampaignTargets");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).ValueGeneratedOnAdd();
        });
        modelBuilder.Entity<DiscountCampaignSnapshotEntity>(entity =>
        {
            entity.ToTable("DiscountCampaignSnapshots");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).ValueGeneratedOnAdd();
            entity.Property(item => item.PreviousPrice).HasPrecision(18, 2);
            entity.Property(item => item.PreviousOriginalPrice).HasPrecision(18, 2);
        });
        modelBuilder.Entity<HomeBannerEntity>(entity =>
        {
            entity.ToTable("HomeBanners");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).ValueGeneratedOnAdd();
        });
        modelBuilder.Entity<BroadcastEntity>(entity =>
        {
            entity.ToTable("Broadcasts");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).ValueGeneratedOnAdd();
        });
        modelBuilder.Entity<StoreSettingsEntity>(entity =>
        {
            entity.ToTable("StoreSettings");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).ValueGeneratedNever();
            entity.Property(item => item.DeliveryFee).HasPrecision(18, 2);
            entity.Property(item => item.MinCartAmount).HasPrecision(18, 2);
        });
    }
}
