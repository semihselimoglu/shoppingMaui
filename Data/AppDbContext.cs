using Microsoft.EntityFrameworkCore;

namespace ShoppingMaui.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<CategoryEntity> Categories => Set<CategoryEntity>();
    public DbSet<ProductEntity> Products => Set<ProductEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CategoryEntity>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).ValueGeneratedOnAdd();
        });
        modelBuilder.Entity<ProductEntity>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Price).HasPrecision(18, 2);
            entity.Property(item => item.OriginalPrice).HasPrecision(18, 2);
            entity.HasOne<CategoryEntity>()
                .WithMany()
                .HasForeignKey(item => item.CategoryId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
