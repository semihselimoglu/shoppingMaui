using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.EntityFrameworkCore;
using ShoppingMaui.Data;
using ShoppingMaui.Models;

namespace ShoppingMaui.Services;

public partial class StoreSettingsService : ObservableObject
{
    private readonly IDbContextFactory<AppDbContext> _dbFactory;

    [ObservableProperty]
    public partial StoreSettings Current { get; private set; } = new();

    public StoreSettingsService(IDbContextFactory<AppDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
        using var db = _dbFactory.CreateDbContext();
        DbInitializer.EnsureCreated(db);
        Reload();
    }

    public void Reload()
    {
        using var db = _dbFactory.CreateDbContext();
        EnsureRow(db);
        var row = db.StoreSettings.AsNoTracking().First(item => item.Id == 1);
        Current = Map(row);
    }

    public bool TrySave(
        decimal deliveryFee,
        decimal minCartAmount,
        TimeSpan openTime,
        TimeSpan closeTime,
        out string error)
    {
        error = string.Empty;
        if (deliveryFee < 0)
        {
            error = "Teslimat ücreti negatif olamaz.";
            return false;
        }

        if (minCartAmount < 0)
        {
            error = "Minimum sepet tutarı negatif olamaz.";
            return false;
        }

        using var db = _dbFactory.CreateDbContext();
        EnsureRow(db);
        var row = db.StoreSettings.First(item => item.Id == 1);
        row.DeliveryFee = decimal.Round(deliveryFee, 2);
        row.MinCartAmount = decimal.Round(minCartAmount, 2);
        row.OpenMinutes = ClampMinutes(openTime);
        row.CloseMinutes = ClampMinutes(closeTime);
        db.SaveChanges();
        Current = Map(row);
        return true;
    }

    public bool CanAcceptOrder(decimal eligibleSubtotal, out string error)
    {
        var settings = Current;
        if (!settings.IsOpenNow)
        {
            error = $"Şu an sipariş alınmıyor. Çalışma saati: {settings.HoursText}";
            return false;
        }

        if (settings.MinCartAmount > 0 && eligibleSubtotal < settings.MinCartAmount)
        {
            var remaining = settings.MinCartAmount - eligibleSubtotal;
            error = $"Minimum sepet tutarı {settings.MinCartText}. Sigara ve alkol bu tutara dahil değildir. Kalan: ₺{remaining:0.00}";
            return false;
        }

        error = string.Empty;
        return true;
    }

    private static void EnsureRow(AppDbContext db)
    {
        if (db.StoreSettings.Any(item => item.Id == 1))
            return;

        db.StoreSettings.Add(new StoreSettingsEntity());
        db.SaveChanges();
    }

    private static StoreSettings Map(StoreSettingsEntity row) => new()
    {
        DeliveryFee = row.DeliveryFee,
        MinCartAmount = row.MinCartAmount,
        OpenTime = TimeSpan.FromMinutes(row.OpenMinutes),
        CloseTime = TimeSpan.FromMinutes(row.CloseMinutes)
    };

    private static int ClampMinutes(TimeSpan value) =>
        Math.Clamp((int)Math.Round(value.TotalMinutes), 0, 24 * 60 - 1);
}
