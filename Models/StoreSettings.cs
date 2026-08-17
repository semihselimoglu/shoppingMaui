namespace ShoppingMaui.Models;

public class StoreSettings
{
    public decimal DeliveryFee { get; init; } = 29m;
    public decimal MinCartAmount { get; init; }
    public TimeSpan OpenTime { get; init; } = new(8, 0, 0);
    public TimeSpan CloseTime { get; init; } = new(22, 0, 0);

    public string DeliveryFeeText => $"₺{DeliveryFee:0.00}";
    public string MinCartText => $"₺{MinCartAmount:0.00}";
    public string HoursText => $"{Format(OpenTime)} – {Format(CloseTime)}";

    public bool IsOpenAt(DateTime moment)
    {
        var open = TotalMinutes(OpenTime);
        var close = TotalMinutes(CloseTime);
        if (open == close)
            return true;

        var now = (int)moment.TimeOfDay.TotalMinutes;
        return open < close
            ? now >= open && now < close
            : now >= open || now < close;
    }

    public bool IsOpenNow => IsOpenAt(DateTime.Now);

    private static int TotalMinutes(TimeSpan value) =>
        Math.Clamp((int)value.TotalMinutes, 0, 24 * 60 - 1);

    private static string Format(TimeSpan value) =>
        $"{TotalMinutes(value) / 60:00}:{TotalMinutes(value) % 60:00}";
}
