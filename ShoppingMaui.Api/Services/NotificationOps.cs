using System.Globalization;
using Microsoft.EntityFrameworkCore;
using ShoppingMaui.Api.Data;

namespace ShoppingMaui.Api.Services;

public static class NotificationOps
{
    private static readonly CultureInfo TrCulture = new("tr-TR");

    public static void AddOrderReceived(AppDbContext db, OrderEntity order) =>
        AddForUser(
            db,
            order.UserId,
            NotificationKind.OrderReceived,
            "Siparişiniz alındı",
            $"#{order.Number} alındı, en kısa sürede hazırlanacak.",
            order.Number);

    public static void AddOrderPreparing(AppDbContext db, OrderEntity order) =>
        AddForUser(
            db,
            order.UserId,
            NotificationKind.OrderPreparing,
            "Siparişiniz hazırlanıyor",
            $"#{order.Number} toplanmaya başladı.",
            order.Number);

    public static void AddOrderOnTheWay(AppDbContext db, OrderEntity order) =>
        AddForUser(
            db,
            order.UserId,
            NotificationKind.OrderOnTheWay,
            "Siparişiniz yola çıktı",
            string.IsNullOrWhiteSpace(order.CourierName)
                ? $"#{order.Number} kurye ile yola çıktı."
                : $"#{order.Number} kurye ({order.CourierName}) ile yola çıktı.",
            order.Number);

    public static void AddOrderDelivered(AppDbContext db, OrderEntity order) =>
        AddForUser(
            db,
            order.UserId,
            NotificationKind.OrderDelivered,
            "Siparişiniz teslim edildi",
            $"#{order.Number} teslim edildi.",
            order.Number);

    public static void AddOrderDeliveryFailed(AppDbContext db, OrderEntity order) =>
        AddForUser(
            db,
            order.UserId,
            NotificationKind.OrderDeliveryFailed,
            "Teslimat tamamlanamadı",
            string.IsNullOrWhiteSpace(order.FailReason)
                ? $"#{order.Number} teslim edilemedi."
                : $"#{order.Number}: {order.FailReason}",
            order.Number);

    public static void AddOrderCancelled(AppDbContext db, OrderEntity order) =>
        AddForUser(
            db,
            order.UserId,
            NotificationKind.OrderCancelled,
            "Siparişiniz iptal edildi",
            string.IsNullOrWhiteSpace(order.CancelReason)
                ? $"#{order.Number} iptal edildi."
                : $"#{order.Number}: {order.CancelReason}",
            order.Number);

    public static int NotifyCustomers(AppDbContext db, string title, string message)
    {
        title = title.Trim();
        message = message.Trim();
        if (title.Length == 0 || message.Length == 0)
            return 0;

        var userIds = db.Users
            .AsNoTracking()
            .Where(item => !item.IsAdmin && !item.IsCourier)
            .Select(item => item.Id)
            .ToList();

        var timeText = DateTime.Now.ToString("HH:mm", TrCulture);
        foreach (var userId in userIds)
        {
            db.Notifications.Add(new NotificationEntity
            {
                UserId = userId,
                Kind = NotificationKind.Campaign,
                Title = title,
                Message = message,
                TimeText = timeText,
                IsRead = false
            });
        }

        db.SaveChanges();
        return userIds.Count;
    }

    public static void AddForUser(
        AppDbContext db,
        int userId,
        NotificationKind kind,
        string title,
        string message,
        string? orderNumber = null)
    {
        if (userId <= 0)
            return;

        db.Notifications.Add(new NotificationEntity
        {
            UserId = userId,
            Kind = kind,
            Title = title,
            Message = message,
            TimeText = DateTime.Now.ToString("HH:mm", TrCulture),
            OrderNumber = orderNumber,
            IsRead = false
        });
    }
}
