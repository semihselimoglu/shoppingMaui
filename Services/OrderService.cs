using System.Collections.ObjectModel;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using ShoppingMaui.Data;
using ShoppingMaui.Models;

namespace ShoppingMaui.Services;

public class OrderService
{
    private readonly IDbContextFactory<AppDbContext> _dbFactory;
    private readonly AuthService _auth;
    private readonly NotificationService _notifications;

    public ObservableCollection<Order> Orders { get; } = [];
    public ObservableCollection<Order> AllOrders { get; } = [];

    public OrderService(
        IDbContextFactory<AppDbContext> dbFactory,
        AuthService auth,
        NotificationService notifications)
    {
        _dbFactory = dbFactory;
        _auth = auth;
        _notifications = notifications;
        _auth.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(AuthService.UserId) or null)
                Load();
        };
        Load();
    }

    public Order Place(
        IReadOnlyList<CartLine> lines,
        string note,
        PaymentMethod paymentMethod,
        string addressTitle,
        string addressDetail,
        decimal subtotal,
        decimal deliveryFee,
        decimal discount,
        decimal total)
    {
        if (_auth.UserId is not int userId)
            throw new InvalidOperationException("Giriş yapılmadan sipariş verilemez.");

        var createdAt = DateTime.Now;
        var quantity = lines.Sum(line => line.Quantity);
        var entity = new OrderEntity
        {
            UserId = userId,
            Number = $"MM-{createdAt:ddHHmmss}",
            CreatedAt = createdAt,
            Summary = $"{quantity} ürün • Siparişiniz alındı.",
            Note = note.Trim(),
            PaymentMethod = paymentMethod,
            AddressTitle = addressTitle.Trim(),
            AddressDetail = addressDetail.Trim(),
            Subtotal = subtotal,
            DeliveryFee = deliveryFee,
            Discount = discount,
            Total = total,
            Progress = 0.1,
            Status = OrderStatus.New,
            Lines = lines.Select(line => new OrderLineEntity
            {
                Name = line.Name,
                Quantity = line.Quantity,
                Price = line.Product.Price,
                ImageUrl = line.ImageUrl
            }).ToList()
        };

        using var db = _dbFactory.CreateDbContext();
        db.Orders.Add(entity);
        db.SaveChanges();

        var order = Map(entity, CurrentCustomer());
        Orders.Insert(0, order);
        InsertAll(order);
        _notifications.AddReceived(order);
        return order;
    }

    public Order? Find(string number) =>
        Orders.FirstOrDefault(order => order.Number == number)
        ?? AllOrders.FirstOrDefault(order => order.Number == number);

    public Order? Cancel(string number, string reason)
    {
        var existing = Find(number);
        if (existing is null || !existing.CanCancel || _auth.UserId is not int userId)
            return null;

        using var db = _dbFactory.CreateDbContext();
        var entity = db.Orders
            .Include(item => item.Lines)
            .FirstOrDefault(item => item.Number == number && item.UserId == userId);
        if (entity is null || entity.Status is not (OrderStatus.New or OrderStatus.Preparing))
            return null;

        entity.Summary = "Sipariş iptal edildi.";
        entity.CancelReason = reason.Trim();
        entity.Progress = 0;
        entity.Status = OrderStatus.Cancelled;
        db.SaveChanges();

        var cancelled = Map(entity, CurrentCustomer());
        Replace(existing, cancelled);
        _notifications.AddCancelled(cancelled);
        return cancelled;
    }

    public Order? MarkOnTheWay(string number)
    {
        var existing = Find(number);
        if (existing is null || existing.Status is not OrderStatus.Preparing || _auth.UserId is not int userId)
            return null;

        using var db = _dbFactory.CreateDbContext();
        var entity = db.Orders
            .Include(item => item.Lines)
            .FirstOrDefault(item => item.Number == number && item.UserId == userId);
        if (entity is null || entity.Status is not OrderStatus.Preparing)
            return null;

        entity.Summary = $"{entity.Lines.Sum(item => item.Quantity)} ürün • Kurye yolda.";
        entity.Progress = 0.75;
        entity.Status = OrderStatus.OnTheWay;
        db.SaveChanges();

        var updated = Map(entity, CurrentCustomer());
        Replace(existing, updated);
        _notifications.AddOnTheWay(updated);
        return updated;
    }

    public Order? AdminSetStatus(string number, OrderStatus status, string? reason = null)
    {
        using var db = _dbFactory.CreateDbContext();
        var entity = db.Orders
            .Include(item => item.Lines)
            .FirstOrDefault(item => item.Number == number);
        if (entity is null)
            return null;

        if (!CanAdminChange(entity.Status, status))
            return null;

        var quantity = entity.Lines.Sum(item => item.Quantity);
        switch (status)
        {
            case OrderStatus.Preparing:
                entity.Summary = $"{quantity} ürün • Siparişiniz toplanıyor.";
                entity.Progress = 0.25;
                entity.CancelReason = string.Empty;
                break;
            case OrderStatus.OnTheWay:
                entity.Summary = $"{quantity} ürün • Kurye yolda.";
                entity.Progress = 0.75;
                entity.CancelReason = string.Empty;
                break;
            case OrderStatus.Delivered:
                entity.Summary = "Sipariş teslim edildi.";
                entity.Progress = 1;
                entity.CancelReason = string.Empty;
                break;
            case OrderStatus.Cancelled:
                entity.Summary = "Sipariş iptal edildi.";
                entity.CancelReason = reason?.Trim() ?? string.Empty;
                entity.Progress = 0;
                break;
            default:
                return null;
        }

        entity.Status = status;
        db.SaveChanges();

        var user = db.Users.AsNoTracking().FirstOrDefault(item => item.Id == entity.UserId);
        var updated = Map(entity, user);
        Replace(Find(number) ?? updated, updated);

        switch (status)
        {
            case OrderStatus.Preparing:
                _notifications.AddPreparing(updated);
                break;
            case OrderStatus.OnTheWay:
                _notifications.AddOnTheWay(updated);
                break;
            case OrderStatus.Delivered:
                _notifications.AddDelivered(updated);
                break;
            case OrderStatus.Cancelled:
                _notifications.AddCancelled(updated);
                break;
        }

        return updated;
    }

    public void ReloadAll()
    {
        AllOrders.Clear();
        using var db = _dbFactory.CreateDbContext();
        var users = db.Users.AsNoTracking().ToDictionary(item => item.Id);
        var rows = db.Orders
            .AsNoTracking()
            .Include(item => item.Lines)
            .OrderByDescending(item => item.CreatedAt)
            .ToList();

        foreach (var row in rows)
        {
            users.TryGetValue(row.UserId, out var user);
            AllOrders.Add(Map(row, user));
        }
    }

    private void Load()
    {
        Orders.Clear();
        if (_auth.UserId is not int userId)
            return;

        using var db = _dbFactory.CreateDbContext();
        var user = db.Users.AsNoTracking().FirstOrDefault(item => item.Id == userId);
        var rows = db.Orders
            .AsNoTracking()
            .Include(item => item.Lines)
            .Where(item => item.UserId == userId)
            .OrderByDescending(item => item.CreatedAt)
            .ToList();

        foreach (var row in rows)
            Orders.Add(Map(row, user));
    }

    private void InsertAll(Order order)
    {
        var index = AllOrders.ToList().FindIndex(item => item.Number == order.Number);
        if (index >= 0)
            AllOrders[index] = order;
        else
            AllOrders.Insert(0, order);
    }

    private void Replace(Order existing, Order updated)
    {
        ReplaceIn(Orders, existing.Number, updated);
        ReplaceIn(AllOrders, existing.Number, updated);
    }

    private static void ReplaceIn(ObservableCollection<Order> list, string number, Order updated)
    {
        var index = list.ToList().FindIndex(item => item.Number == number);
        if (index >= 0)
            list[index] = updated;
        else
            list.Insert(0, updated);
    }

    private static bool CanAdminChange(OrderStatus current, OrderStatus next) => next switch
    {
        OrderStatus.Preparing => current is OrderStatus.New,
        OrderStatus.OnTheWay => current is OrderStatus.New or OrderStatus.Preparing,
        OrderStatus.Delivered => current is OrderStatus.OnTheWay,
        OrderStatus.Cancelled => current is not OrderStatus.Delivered and not OrderStatus.Cancelled,
        _ => false
    };

    private UserEntity CurrentCustomer() => new()
    {
        Id = _auth.UserId ?? 0,
        FullName = _auth.FullName,
        Phone = _auth.Phone,
        Email = _auth.Email
    };

    private static Order Map(OrderEntity entity, UserEntity? user)
    {
        var culture = new CultureInfo("tr-TR");
        return new Order
        {
            Number = entity.Number,
            UserId = entity.UserId,
            CustomerName = user?.FullName ?? string.Empty,
            CustomerPhone = user?.Phone ?? string.Empty,
            DateText = entity.CreatedAt.ToString("d MMMM, HH:mm", culture),
            TimeText = entity.CreatedAt.ToString("HH:mm", culture),
            Summary = entity.Summary,
            Note = entity.Note,
            PaymentMethod = entity.PaymentMethod,
            AddressTitle = entity.AddressTitle,
            AddressDetail = entity.AddressDetail,
            CancelReason = entity.CancelReason,
            Subtotal = entity.Subtotal,
            DeliveryFee = entity.DeliveryFee,
            Discount = entity.Discount,
            Total = entity.Total,
            Progress = entity.Progress,
            Status = entity.Status,
            Items = entity.Lines.Select(line => new OrderLine
            {
                Name = line.Name,
                Quantity = line.Quantity,
                Price = line.Price,
                ImageUrl = line.ImageUrl
            }).ToList()
        };
    }
}
