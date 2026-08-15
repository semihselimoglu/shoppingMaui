using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using ShoppingMaui.Models;

namespace ShoppingMaui.Services;

public partial class NotificationService : ObservableObject
{
    public ObservableCollection<AppNotification> Items { get; } = [];

    [ObservableProperty]
    public partial int UnreadCount { get; private set; }

    public NotificationService()
    {
        Add(new AppNotification
        {
            Kind = NotificationKind.Campaign,
            Title = "Haftanın Fırsatı",
            Message = "Taze meyvelerde %20 indirim seni bekliyor.",
            TimeText = "Bugün"
        });
    }

    public void AddPreparing(Order order) =>
        Add(new AppNotification
        {
            Kind = NotificationKind.OrderPreparing,
            Title = "Siparişiniz hazırlanıyor",
            Message = $"#{order.Number} toplanmaya başladı.",
            TimeText = NowText(),
            OrderNumber = order.Number
        });

    public void AddOnTheWay(Order order) =>
        Add(new AppNotification
        {
            Kind = NotificationKind.OrderOnTheWay,
            Title = "Siparişiniz yola çıktı",
            Message = $"#{order.Number} kurye ile yola çıktı.",
            TimeText = NowText(),
            OrderNumber = order.Number
        });

    public void AddCancelled(Order order) =>
        Add(new AppNotification
        {
            Kind = NotificationKind.OrderCancelled,
            Title = "Siparişiniz iptal edildi",
            Message = string.IsNullOrWhiteSpace(order.CancelReason)
                ? $"#{order.Number} iptal edildi."
                : $"#{order.Number}: {order.CancelReason}",
            TimeText = NowText(),
            OrderNumber = order.Number
        });

    public void MarkAllRead()
    {
        foreach (var item in Items)
            item.IsRead = true;

        RefreshUnread();
    }

    private void Add(AppNotification notification)
    {
        Items.Insert(0, notification);
        RefreshUnread();
    }

    private void RefreshUnread() => UnreadCount = Items.Count(item => !item.IsRead);

    private static string NowText() => DateTime.Now.ToString("HH:mm", new CultureInfo("tr-TR"));
}
