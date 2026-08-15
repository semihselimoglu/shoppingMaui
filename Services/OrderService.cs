using System.Collections.ObjectModel;
using System.Globalization;
using ShoppingMaui.Models;

namespace ShoppingMaui.Services;

public class OrderService
{
    private readonly NotificationService _notifications;

    public ObservableCollection<Order> Orders { get; } = [];

    public OrderService(NotificationService notifications)
    {
        _notifications = notifications;
    }

    public Order Place(
        IReadOnlyList<CartLine> lines,
        string note,
        decimal subtotal,
        decimal deliveryFee,
        decimal discount,
        decimal total)
    {
        var quantity = lines.Sum(line => line.Quantity);
        var order = new Order
        {
            Number = $"MM-{DateTime.Now:ddHHmmss}",
            DateText = DateTime.Now.ToString("d MMMM, HH:mm", new CultureInfo("tr-TR")),
            Summary = $"{quantity} ürün • Siparişiniz toplanıyor.",
            Note = note.Trim(),
            Subtotal = subtotal,
            DeliveryFee = deliveryFee,
            Discount = discount,
            Total = total,
            Progress = 0.25,
            Status = OrderStatus.Preparing,
            Items = lines.Select(line => new OrderLine
            {
                Name = line.Name,
                Quantity = line.Quantity,
                Price = line.Product.Price,
                ImageUrl = line.ImageUrl
            }).ToList()
        };

        Orders.Insert(0, order);
        _notifications.AddPreparing(order);
        return order;
    }

    public Order? Find(string number) =>
        Orders.FirstOrDefault(order => order.Number == number);

    public Order? Cancel(string number, string reason)
    {
        var existing = Find(number);
        if (existing is null || !existing.CanCancel)
            return null;

        var cancelled = new Order
        {
            Number = existing.Number,
            DateText = existing.DateText,
            Summary = "Sipariş iptal edildi.",
            Note = existing.Note,
            CancelReason = reason.Trim(),
            Subtotal = existing.Subtotal,
            DeliveryFee = existing.DeliveryFee,
            Discount = existing.Discount,
            Total = existing.Total,
            Progress = 0,
            Status = OrderStatus.Cancelled,
            Items = existing.Items
        };

        var index = Orders.IndexOf(existing);
        if (index >= 0)
            Orders[index] = cancelled;
        else
            Orders.Insert(0, cancelled);

        _notifications.AddCancelled(cancelled);
        return cancelled;
    }

    public Order? MarkOnTheWay(string number)
    {
        var existing = Find(number);
        if (existing is null || existing.Status is not OrderStatus.Preparing)
            return null;

        var updated = new Order
        {
            Number = existing.Number,
            DateText = existing.DateText,
            Summary = $"{existing.Items.Sum(item => item.Quantity)} ürün • Kurye yolda.",
            Note = existing.Note,
            CancelReason = existing.CancelReason,
            Subtotal = existing.Subtotal,
            DeliveryFee = existing.DeliveryFee,
            Discount = existing.Discount,
            Total = existing.Total,
            Progress = 0.75,
            Status = OrderStatus.OnTheWay,
            Items = existing.Items
        };

        var index = Orders.IndexOf(existing);
        if (index >= 0)
            Orders[index] = updated;

        _notifications.AddOnTheWay(updated);
        return updated;
    }
}
