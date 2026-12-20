using CommunityToolkit.Mvvm.ComponentModel;
using ShoppingMaui.Models;
using ShoppingMaui.Services.Api;

namespace ShoppingMaui.Services;

public partial class StoreSettingsService : ObservableObject
{
    private readonly MarketApi _api;

    [ObservableProperty]
    public partial StoreSettings Current { get; private set; } = new();

    public StoreSettingsService(MarketApi api)
    {
        _api = api;
        _ = Task.Run(Reload);
    }

    public void Reload()
    {
        var row = _api.Get<SettingsDto>("api/settings");
        if (row is null)
            return;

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

        var saved = _api.Put<SettingsDto>("api/settings", new SettingsDto
        {
            DeliveryFee = decimal.Round(deliveryFee, 2),
            MinCartAmount = decimal.Round(minCartAmount, 2),
            OpenMinutes = ClampMinutes(openTime),
            CloseMinutes = ClampMinutes(closeTime)
        });
        if (saved is null)
        {
            error = string.IsNullOrWhiteSpace(_api.LastError) ? "Ayarlar kaydedilemedi." : _api.LastError;
            return false;
        }

        Current = Map(saved);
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

    private static StoreSettings Map(SettingsDto row) => new()
    {
        DeliveryFee = row.DeliveryFee,
        MinCartAmount = row.MinCartAmount,
        OpenTime = TimeSpan.FromMinutes(row.OpenMinutes),
        CloseTime = TimeSpan.FromMinutes(row.CloseMinutes)
    };

    private static int ClampMinutes(TimeSpan value) =>
        Math.Clamp((int)Math.Round(value.TotalMinutes), 0, 24 * 60 - 1);
}
