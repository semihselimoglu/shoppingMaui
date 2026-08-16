using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.EntityFrameworkCore;
using ShoppingMaui.Data;
using ShoppingMaui.Models;

namespace ShoppingMaui.Services;

public partial class NotificationService : ObservableObject
{
    private readonly IDbContextFactory<AppDbContext> _dbFactory;
    private readonly AuthService _auth;

    public ObservableCollection<AppNotification> Items { get; } = [];

    [ObservableProperty]
    public partial int UnreadCount { get; private set; }

    public NotificationService(IDbContextFactory<AppDbContext> dbFactory, AuthService auth)
    {
        _dbFactory = dbFactory;
        _auth = auth;
        _auth.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(AuthService.UserId) or null)
                Load();
        };
        Load();
    }

    public void AddReceived(Order order) =>
        AddForUser(
            order.UserId,
            NotificationKind.OrderReceived,
            "Siparişiniz alındı",
            $"#{order.Number} alındı, en kısa sürede hazırlanacak.",
            order.Number);

    public void AddPreparing(Order order) =>
        AddForUser(
            order.UserId,
            NotificationKind.OrderPreparing,
            "Siparişiniz hazırlanıyor",
            $"#{order.Number} toplanmaya başladı.",
            order.Number);

    public void AddOnTheWay(Order order) =>
        AddForUser(
            order.UserId,
            NotificationKind.OrderOnTheWay,
            "Siparişiniz yola çıktı",
            string.IsNullOrWhiteSpace(order.CourierName)
                ? $"#{order.Number} kurye ile yola çıktı."
                : $"#{order.Number} kurye ({order.CourierName}) ile yola çıktı.",
            order.Number);

    public void AddDelivered(Order order) =>
        AddForUser(
            order.UserId,
            NotificationKind.OrderDelivered,
            "Siparişiniz teslim edildi",
            $"#{order.Number} teslim edildi.",
            order.Number);

    public void AddDeliveryFailed(Order order) =>
        AddForUser(
            order.UserId,
            NotificationKind.OrderDeliveryFailed,
            "Teslimat tamamlanamadı",
            string.IsNullOrWhiteSpace(order.FailReason)
                ? $"#{order.Number} teslim edilemedi."
                : $"#{order.Number}: {order.FailReason}",
            order.Number);

    public void AddCancelled(Order order) =>
        AddForUser(
            order.UserId,
            NotificationKind.OrderCancelled,
            "Siparişiniz iptal edildi",
            string.IsNullOrWhiteSpace(order.CancelReason)
                ? $"#{order.Number} iptal edildi."
                : $"#{order.Number}: {order.CancelReason}",
            order.Number);

    public int NotifyCustomers(string title, string message)
    {
        title = title.Trim();
        message = message.Trim();
        if (title.Length == 0 || message.Length == 0)
            return 0;

        using var db = _dbFactory.CreateDbContext();
        var userIds = db.Users
            .AsNoTracking()
            .Where(item => !item.IsAdmin && !item.IsCourier)
            .Select(item => item.Id)
            .ToList();

        var timeText = DateTime.Now.ToString("HH:mm", new CultureInfo("tr-TR"));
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

        if (_auth.UserId is int current && userIds.Contains(current))
            Load();

        return userIds.Count;
    }

    public void MarkAllRead()
    {
        foreach (var item in Items)
            item.IsRead = true;

        if (_auth.UserId is int userId)
        {
            using var db = _dbFactory.CreateDbContext();
            foreach (var row in db.Notifications.Where(item => item.UserId == userId && !item.IsRead))
                row.IsRead = true;
            db.SaveChanges();
        }

        RefreshUnread();
    }

    private void AddForUser(int userId, NotificationKind kind, string title, string message, string? orderNumber)
    {
        if (userId <= 0)
            return;

        var timeText = DateTime.Now.ToString("HH:mm", new CultureInfo("tr-TR"));
        var entity = new NotificationEntity
        {
            UserId = userId,
            Kind = kind,
            Title = title,
            Message = message,
            TimeText = timeText,
            OrderNumber = orderNumber,
            IsRead = false
        };

        using var db = _dbFactory.CreateDbContext();
        db.Notifications.Add(entity);
        db.SaveChanges();

        if (_auth.UserId == userId)
        {
            Items.Insert(0, Map(entity));
            RefreshUnread();
        }
    }

    private void Load()
    {
        Items.Clear();
        if (_auth.UserId is int userId)
        {
            using var db = _dbFactory.CreateDbContext();
            var rows = db.Notifications
                .AsNoTracking()
                .Where(item => item.UserId == userId)
                .OrderByDescending(item => item.Id)
                .ToList();

            foreach (var row in rows)
                Items.Add(Map(row));
        }

        RefreshUnread();
    }

    private void RefreshUnread() => UnreadCount = Items.Count(item => !item.IsRead);

    private static AppNotification Map(NotificationEntity entity) => new()
    {
        Id = entity.Id.ToString(),
        Kind = entity.Kind,
        Title = entity.Title,
        Message = entity.Message,
        TimeText = entity.TimeText,
        OrderNumber = entity.OrderNumber,
        IsRead = entity.IsRead
    };
}
