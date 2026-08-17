using Microsoft.EntityFrameworkCore;

namespace ShoppingMaui.Data;

public static class DbInitializer
{
    public static void EnsureCreated(AppDbContext db)
    {
        db.Database.EnsureCreated();
        db.Database.ExecuteSqlRaw(
            """
            CREATE TABLE IF NOT EXISTS Users (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                FullName TEXT NOT NULL,
                Phone TEXT NOT NULL,
                Email TEXT NOT NULL,
                Password TEXT NOT NULL,
                IsAdmin INTEGER NOT NULL DEFAULT 0,
                SelectedAddressId INTEGER NULL
            );
            CREATE TABLE IF NOT EXISTS Addresses (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                UserId INTEGER NOT NULL,
                Title TEXT NOT NULL,
                Detail TEXT NOT NULL,
                IsDefault INTEGER NOT NULL
            );
            CREATE TABLE IF NOT EXISTS Orders (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                UserId INTEGER NOT NULL,
                Number TEXT NOT NULL,
                CreatedAt TEXT NOT NULL,
                Summary TEXT NOT NULL,
                Note TEXT NOT NULL,
                PaymentMethod INTEGER NOT NULL,
                AddressTitle TEXT NOT NULL,
                AddressDetail TEXT NOT NULL,
                CancelReason TEXT NOT NULL,
                Subtotal TEXT NOT NULL,
                DeliveryFee TEXT NOT NULL,
                Discount TEXT NOT NULL,
                Total TEXT NOT NULL,
                Progress REAL NOT NULL,
                Status INTEGER NOT NULL
            );
            CREATE TABLE IF NOT EXISTS OrderLines (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                OrderId INTEGER NOT NULL,
                Name TEXT NOT NULL,
                Quantity INTEGER NOT NULL,
                Price TEXT NOT NULL,
                ImageUrl TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS CartLines (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                UserId INTEGER NOT NULL,
                ProductId TEXT NOT NULL,
                Quantity INTEGER NOT NULL
            );
            CREATE TABLE IF NOT EXISTS Favorites (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                UserId INTEGER NOT NULL,
                ProductId TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS Notifications (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                UserId INTEGER NOT NULL,
                Kind INTEGER NOT NULL,
                Title TEXT NOT NULL,
                Message TEXT NOT NULL,
                TimeText TEXT NOT NULL,
                OrderNumber TEXT NULL,
                IsRead INTEGER NOT NULL
            );
            """);

        TryAddColumn(db, "ALTER TABLE Users ADD COLUMN IsAdmin INTEGER NOT NULL DEFAULT 0;");
        TryAddColumn(db, "ALTER TABLE Products ADD COLUMN Description TEXT NOT NULL DEFAULT '';");
        TryAddColumn(db, "ALTER TABLE Products ADD COLUMN Sku TEXT NOT NULL DEFAULT '';");
        TryAddColumn(db, "ALTER TABLE Products ADD COLUMN Stock INTEGER NOT NULL DEFAULT 0;");
        TryAddColumn(db, "ALTER TABLE Products ADD COLUMN IsActive INTEGER NOT NULL DEFAULT 1;");
        TryAddColumn(db, "ALTER TABLE Categories ADD COLUMN IconKey TEXT NOT NULL DEFAULT 'category';");
        TryAddColumn(db, "ALTER TABLE Categories ADD COLUMN SortOrder INTEGER NOT NULL DEFAULT 0;");
        TryAddColumn(db, "ALTER TABLE Categories ADD COLUMN IsActive INTEGER NOT NULL DEFAULT 1;");
        TryAddColumn(db, "ALTER TABLE Users ADD COLUMN IsCourier INTEGER NOT NULL DEFAULT 0;");
        TryAddColumn(db, "ALTER TABLE Orders ADD COLUMN CourierId INTEGER NULL;");
        TryAddColumn(db, "ALTER TABLE Orders ADD COLUMN CourierName TEXT NOT NULL DEFAULT '';");
        TryAddColumn(db, "ALTER TABLE Orders ADD COLUMN FailReason TEXT NOT NULL DEFAULT '';");
        db.Database.ExecuteSqlRaw(
            """
            CREATE TABLE IF NOT EXISTS DiscountCampaigns (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Title TEXT NOT NULL,
                Percent TEXT NOT NULL,
                Scope INTEGER NOT NULL,
                StartAt TEXT NOT NULL,
                EndAt TEXT NULL,
                IsActive INTEGER NOT NULL DEFAULT 1,
                IsApplied INTEGER NOT NULL DEFAULT 0,
                CouponCode TEXT NOT NULL DEFAULT ''
            );
            CREATE TABLE IF NOT EXISTS DiscountCampaignTargets (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                CampaignId INTEGER NOT NULL,
                CategoryId INTEGER NULL,
                ProductId TEXT NULL
            );
            CREATE TABLE IF NOT EXISTS DiscountCampaignSnapshots (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                CampaignId INTEGER NOT NULL,
                ProductId TEXT NOT NULL,
                PreviousPrice TEXT NOT NULL,
                PreviousOriginalPrice TEXT NULL,
                PreviousIsCampaign INTEGER NOT NULL,
                PreviousIsDiscountBadge INTEGER NOT NULL,
                PreviousBadge TEXT NULL
            );
            CREATE TABLE IF NOT EXISTS HomeBanners (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Eyebrow TEXT NOT NULL,
                Title TEXT NOT NULL,
                ImageUrl TEXT NOT NULL,
                IsActive INTEGER NOT NULL DEFAULT 0
            );
            CREATE TABLE IF NOT EXISTS Broadcasts (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Title TEXT NOT NULL,
                Message TEXT NOT NULL,
                SentAt TEXT NOT NULL
            );
            """);
        TryAddColumn(db, "ALTER TABLE DiscountCampaigns ADD COLUMN CouponCode TEXT NOT NULL DEFAULT '';");
        TryAddColumn(db, "ALTER TABLE Products ADD COLUMN ExcludeFromMinCart INTEGER NOT NULL DEFAULT 0;");
        TryAddColumn(db, "ALTER TABLE Orders ADD COLUMN StockHeld INTEGER NOT NULL DEFAULT 0;");
        TryAddColumn(db, "ALTER TABLE OrderLines ADD COLUMN ProductId TEXT NOT NULL DEFAULT '';");
        db.Database.ExecuteSqlRaw(
            """
            CREATE TABLE IF NOT EXISTS StoreSettings (
                Id INTEGER PRIMARY KEY,
                DeliveryFee TEXT NOT NULL,
                MinCartAmount TEXT NOT NULL,
                OpenMinutes INTEGER NOT NULL,
                CloseMinutes INTEGER NOT NULL
            );
            """);
        if (!db.StoreSettings.Any())
        {
            db.StoreSettings.Add(new StoreSettingsEntity());
            db.SaveChanges();
        }
    }

    private static void TryAddColumn(AppDbContext db, string sql)
    {
        try
        {
            db.Database.ExecuteSqlRaw(sql);
        }
        catch (Exception)
        {
            // Column already exists on databases created with the current schema.
        }
    }
}
