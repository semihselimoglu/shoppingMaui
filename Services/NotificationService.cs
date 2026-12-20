using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using ShoppingMaui.Helpers;
using ShoppingMaui.Models;
using ShoppingMaui.Services.Api;

namespace ShoppingMaui.Services;

public partial class NotificationService : ObservableObject
{
    private readonly MarketApi _api;
    private readonly AuthService _auth;

    public ObservableCollection<AppNotification> Items { get; } = [];

    [ObservableProperty]
    public partial int UnreadCount { get; private set; }

    public NotificationService(MarketApi api, AuthService auth)
    {
        _api = api;
        _auth = auth;
        _auth.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(AuthService.UserId) or null)
                _ = Task.Run(Load);
        };
        _ = Task.Run(Load);
    }

    // Order notifications are created server-side on order mutations; reload if current user is affected.
    public void AddReceived(Order order) => RefreshIfCurrentUser(order);
    public void AddPreparing(Order order) => RefreshIfCurrentUser(order);
    public void AddOnTheWay(Order order) => RefreshIfCurrentUser(order);
    public void AddDelivered(Order order) => RefreshIfCurrentUser(order);
    public void AddDeliveryFailed(Order order) => RefreshIfCurrentUser(order);
    public void AddCancelled(Order order) => RefreshIfCurrentUser(order);

    public int NotifyCustomers(string title, string message)
    {
        title = title.Trim();
        message = message.Trim();
        if (title.Length == 0 || message.Length == 0)
            return 0;

        var response = _api.Post<BroadcastNotifyResponse>("api/notifications/broadcast", new BroadcastRequest
        {
            Title = title,
            Message = message
        });
        return response?.Count ?? 0;
    }

    public void MarkAllRead()
    {
        foreach (var item in Items)
            item.IsRead = true;

        if (_auth.UserId is not null)
            _ = Task.Run(() => _api.Post("api/notifications/read-all"));

        RefreshUnread();
    }

    public void Reload() => Load();

    private void RefreshIfCurrentUser(Order order)
    {
        if (_auth.UserId == order.UserId)
            Load();
    }

    private void Load()
    {
        var rows = _auth.UserId is null
            ? []
            : _api.Get<List<NotificationDto>>("api/notifications") ?? [];

        UiThread.Invoke(() =>
        {
            Items.Clear();
            foreach (var row in rows)
                Items.Add(Map(row));
            RefreshUnread();
        });
    }

    private void RefreshUnread() => UnreadCount = Items.Count(item => !item.IsRead);

    private static AppNotification Map(NotificationDto entity) => new()
    {
        Id = entity.Id.ToString(),
        Kind = (NotificationKind)entity.Kind,
        Title = entity.Title,
        Message = entity.Message,
        TimeText = entity.TimeText,
        OrderNumber = entity.OrderNumber,
        IsRead = entity.IsRead
    };
}
