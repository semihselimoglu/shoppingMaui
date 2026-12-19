using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using ShoppingMaui.Api.Data;
using ShoppingMaui.Api.Services;
using Xunit;

namespace ShoppingMaui.Api.Tests;

public class BackendServicesTests
{
    private static (AppDbContext Db, SqliteConnection Conn) CreateInMemoryDb()
    {
        var conn = new SqliteConnection("Data Source=:memory:");
        conn.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(conn)
            .Options;
        var db = new AppDbContext(options);
        db.Database.EnsureCreated();
        return (db, conn);
    }

    [Fact]
    public void PasswordService_HashesAndVerifies_AndUpgradesLegacyPlaintext()
    {
        var user = new UserEntity { Id = 1, Email = "test@mahalle.com" };
        user.Password = PasswordService.Hash(user, "Secret123");

        Assert.StartsWith("AQAAAA", user.Password);
        Assert.True(PasswordService.Verify(user, "Secret123", out var needsRehash));
        Assert.False(needsRehash);
        Assert.False(PasswordService.Verify(user, "WrongPass", out _));

        // Legacy plaintext password compatibility
        user.Password = "plain123";
        Assert.True(PasswordService.Verify(user, "plain123", out needsRehash));
        Assert.True(needsRehash);
    }

    [Fact]
    public void StockOps_HoldsAndReleasesStock_AndRejectsInsufficientStock()
    {
        var (db, conn) = CreateInMemoryDb();
        using var connScope = conn;
        using var dbScope = db;

        db.Products.Add(new ProductEntity { Id = "p1", Name = "Süt", Price = 30m, Stock = 3, IsActive = true });
        db.SaveChanges();

        var tooMuch = new[] { new OrderLineEntity { ProductId = "p1", Name = "Süt", Quantity = 5, Price = 30m } };
        Assert.False(StockOps.TryHold(db, tooMuch, out var err));
        Assert.Contains("yeterli stok yok", err);

        var order = new OrderEntity
        {
            Number = "MM-TEST-1",
            UserId = 1,
            Lines = [new OrderLineEntity { ProductId = "p1", Name = "Süt", Quantity = 3, Price = 30m }]
        };
        Assert.True(StockOps.TryHold(db, order.Lines, out _));
        order.StockHeld = true;
        db.SaveChanges();

        var p1 = db.Products.First(p => p.Id == "p1");
        Assert.Equal(0, p1.Stock);
        Assert.False(p1.IsActive);

        StockOps.Release(db, order);
        db.SaveChanges();

        Assert.Equal(3, p1.Stock);
        Assert.True(p1.IsActive);
        Assert.False(order.StockHeld);
    }

    [Fact]
    public void CampaignOps_AppliesRevertsDiscounts_AndValidatesCoupons()
    {
        var (db, conn) = CreateInMemoryDb();
        using var connScope = conn;
        using var dbScope = db;

        db.Products.Add(new ProductEntity { Id = "p1", Name = "Elma", Price = 100m, Stock = 10, IsActive = true });
        var campaign = new DiscountCampaignEntity
        {
            Title = "Meyve İndirimi",
            Percent = 20m,
            Scope = CampaignOps.ScopeAll,
            StartAt = DateTime.Today.AddDays(-1),
            EndAt = DateTime.Today.AddDays(1),
            IsActive = true
        };
        var coupon = new DiscountCampaignEntity
        {
            Title = "Hoşgeldin",
            Percent = 15m,
            Scope = CampaignOps.ScopeCoupon,
            CouponCode = "HOSGELDIN15",
            StartAt = DateTime.Today.AddDays(-1),
            EndAt = DateTime.Today.AddDays(5),
            IsActive = true
        };
        db.DiscountCampaigns.AddRange(campaign, coupon);
        db.SaveChanges();

        CampaignOps.EnsureCurrent(db);

        var p1 = db.Products.First(p => p.Id == "p1");
        Assert.Equal(80m, p1.Price);
        Assert.Equal(100m, p1.OriginalPrice);
        Assert.True(p1.IsCampaign);
        Assert.Equal("%20", p1.Badge);

        var foundCoupon = CampaignOps.FindActiveCoupon(db, " hosgeldin-15 ");
        Assert.NotNull(foundCoupon);
        Assert.Equal(15m, foundCoupon!.Percent);

        campaign.IsActive = false;
        db.SaveChanges();
        CampaignOps.EnsureCurrent(db);

        p1 = db.Products.First(p => p.Id == "p1");
        Assert.Equal(100m, p1.Price);
        Assert.Null(p1.OriginalPrice);
        Assert.False(p1.IsCampaign);
    }

    [Fact]
    public void NotificationOps_BroadcastNotifiesOnlyCustomers()
    {
        var (db, conn) = CreateInMemoryDb();
        using var connScope = conn;
        using var dbScope = db;

        db.Users.AddRange(
            new UserEntity { FullName = "Admin", Email = "a@m.com", Phone = "05001111111", IsAdmin = true },
            new UserEntity { FullName = "Kurye", Email = "k@m.com", Phone = "05002222222", IsCourier = true },
            new UserEntity { FullName = "Müşteri 1", Email = "m1@m.com", Phone = "05003333333" },
            new UserEntity { FullName = "Müşteri 2", Email = "m2@m.com", Phone = "05004444444" });
        db.SaveChanges();

        var count = NotificationOps.NotifyCustomers(db, "Duyuru", "Yeni ürünler geldi");
        Assert.Equal(2, count);
        Assert.Equal(2, db.Notifications.Count());
    }

    [Fact]
    public void TokenService_CreatesValidJwtWithRole()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "test-signing-key-with-at-least-32-chars!"
            })
            .Build();

        var service = new TokenService(config);
        var token = service.Create(new UserEntity
        {
            Id = 42,
            FullName = "Admin User",
            Email = "admin@mahalle.com",
            IsAdmin = true
        }, remember: true);

        Assert.False(string.IsNullOrWhiteSpace(token));
        Assert.Equal(3, token.Split('.').Length);
    }
}
