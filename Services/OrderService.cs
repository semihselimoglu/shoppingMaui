using System.Collections.ObjectModel;
using System.Globalization;
using ShoppingMaui.Helpers;
using ShoppingMaui.Models;
using ShoppingMaui.Services.Api;

namespace ShoppingMaui.Services;

public class OrderService
{
    private readonly MarketApi _api;
    private readonly AuthService _auth;
    private readonly NotificationService _notifications;
    private readonly CartService _cart;
    private readonly ICatalogService _catalog;

    public ObservableCollection<Order> Orders { get; } = [];
    public ObservableCollection<Order> AllOrders { get; } = [];
    public ObservableCollection<Order> CourierOrders { get; } = [];

    public OrderService(MarketApi api, AuthService auth, NotificationService notifications, CartService cart, ICatalogService catalog)
    {
        _api = api;
        _auth = auth;
        _notifications = notifications;
        _cart = cart;
        _catalog = catalog;
        _auth.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(AuthService.UserId) or null)
            {
                _ = Task.Run(() =>
                {
                    Load();
                    LoadCourier();
                });
            }
        };
        _ = Task.Run(() =>
        {
            Load();
            LoadCourier();
        });
    }

    public Order? Place(
        IReadOnlyList<CartLine> lines,
        string note,
        PaymentMethod paymentMethod,
        string addressTitle,
        string addressDetail,
        decimal subtotal,
        decimal deliveryFee,
        decimal discount,
        decimal total,
        out string error,
        string couponCode = "")
    {
        _ = subtotal;
        _ = deliveryFee;
        _ = total;
        error = string.Empty;
        if (_auth.UserId is null)
        {
            error = "Giriş yapılmadan sipariş verilemez.";
            return null;
        }

        var dto = _api.Post<OrderDto>("api/orders", new PlaceOrderRequest
        {
            Note = note,
            PaymentMethod = (int)paymentMethod,
            AddressTitle = addressTitle,
            AddressDetail = addressDetail,
            CouponCode = couponCode,
            Discount = discount,
            Lines = lines.Select(line => new CartItemDto
            {
                ProductId = line.Product.Id,
                Quantity = line.Quantity
            }).ToList()
        });
        if (dto is null)
        {
            error = string.IsNullOrWhiteSpace(_api.LastError) ? "Sipariş oluşturulamadı." : _api.LastError;
            return null;
        }

        var order = Map(dto);
        Orders.Insert(0, order);
        InsertAll(order);
        _notifications.AddReceived(order);
        _catalog.Invalidate();
        _cart.Reload();
        return order;
    }

    public Order? Find(string number) =>
        Orders.FirstOrDefault(order => order.Number == number)
        ?? AllOrders.FirstOrDefault(order => order.Number == number)
        ?? CourierOrders.FirstOrDefault(order => order.Number == number);

    public Order? AdminDispatch(string number, Courier courier, out string error)
    {
        error = string.Empty;
        var dto = _api.Post<OrderDto>($"api/orders/{Uri.EscapeDataString(number)}/dispatch", new DispatchRequest
        {
            CourierId = courier.Id
        });
        if (dto is null)
        {
            error = string.IsNullOrWhiteSpace(_api.LastError) ? "Sipariş kuryeye verilemedi." : _api.LastError;
            return null;
        }

        var updated = Map(dto);
        Replace(Find(number) ?? updated, updated);
        _notifications.AddOnTheWay(updated);
        return updated;
    }

    public Order? CourierMarkDelivered(string number)
    {
        var dto = _api.Post<OrderDto>($"api/orders/{Uri.EscapeDataString(number)}/delivered");
        if (dto is null)
            return null;

        var updated = Map(dto);
        Replace(Find(number) ?? updated, updated);
        _notifications.AddDelivered(updated);
        return updated;
    }

    public Order? CourierMarkFailed(string number, string reason)
    {
        var dto = _api.Post<OrderDto>($"api/orders/{Uri.EscapeDataString(number)}/failed", new StatusRequest
        {
            Reason = reason
        });
        if (dto is null)
            return null;

        var updated = Map(dto);
        Replace(Find(number) ?? updated, updated);
        _notifications.AddDeliveryFailed(updated);
        return updated;
    }

    public void ReloadCourier() => LoadCourier();

    public Order? Cancel(string number, string reason)
    {
        var existing = Find(number);
        if (existing is null || !existing.CanCancel || _auth.UserId is null)
            return null;

        var dto = _api.Post<OrderDto>($"api/orders/{Uri.EscapeDataString(number)}/cancel", new StatusRequest
        {
            Reason = reason
        });
        if (dto is null)
            return null;

        var cancelled = Map(dto);
        Replace(existing, cancelled);
        _notifications.AddCancelled(cancelled);
        _catalog.Invalidate();
        _cart.Reload();
        return cancelled;
    }

    public Order? AdminSetStatus(string number, OrderStatus status, string? reason = null)
    {
        var dto = _api.Post<OrderDto>($"api/orders/{Uri.EscapeDataString(number)}/status", new StatusRequest
        {
            Status = (int)status,
            Reason = reason
        });
        if (dto is null)
            return null;

        var updated = Map(dto);
        Replace(Find(number) ?? updated, updated);
        switch (status)
        {
            case OrderStatus.Preparing:
                _notifications.AddPreparing(updated);
                break;
            case OrderStatus.Delivered:
                _notifications.AddDelivered(updated);
                break;
            case OrderStatus.Cancelled:
                _notifications.AddCancelled(updated);
                _catalog.Invalidate();
                break;
            case OrderStatus.DeliveryFailed:
                _notifications.AddDeliveryFailed(updated);
                break;
        }

        return updated;
    }

    public void Reload() => Load();

    public void ReloadAll()
    {
        var rows = (_api.Get<List<OrderDto>>("api/orders/all") ?? []).Select(Map).ToList();
        UiThread.Invoke(() =>
        {
            AllOrders.Clear();
            foreach (var order in rows)
                AllOrders.Add(order);
        });
    }

    private void Load()
    {
        var rows = _auth.UserId is null
            ? []
            : (_api.Get<List<OrderDto>>("api/orders") ?? []).Select(Map).ToList();

        UiThread.Invoke(() =>
        {
            Orders.Clear();
            foreach (var order in rows)
                Orders.Add(order);
        });
    }

    private void LoadCourier()
    {
        var rows = !_auth.IsCourier || _auth.UserId is null
            ? []
            : (_api.Get<List<OrderDto>>("api/orders/courier") ?? []).Select(Map).ToList();

        UiThread.Invoke(() =>
        {
            CourierOrders.Clear();
            foreach (var order in rows)
                CourierOrders.Add(order);
        });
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
        ReplaceIfPresent(Orders, existing.Number, updated);
        ReplaceOrInsert(AllOrders, existing.Number, updated);

        if (_auth.IsCourier && _auth.UserId is int courierId && updated.CourierId == courierId)
            ReplaceOrInsert(CourierOrders, existing.Number, updated);
        else
            RemoveIfPresent(CourierOrders, existing.Number);
    }

    private static void ReplaceIfPresent(ObservableCollection<Order> list, string number, Order updated)
    {
        var index = list.ToList().FindIndex(item => item.Number == number);
        if (index >= 0)
            list[index] = updated;
    }

    private static void ReplaceOrInsert(ObservableCollection<Order> list, string number, Order updated)
    {
        var index = list.ToList().FindIndex(item => item.Number == number);
        if (index >= 0)
            list[index] = updated;
        else
            list.Insert(0, updated);
    }

    private static void RemoveIfPresent(ObservableCollection<Order> list, string number)
    {
        var index = list.ToList().FindIndex(item => item.Number == number);
        if (index >= 0)
            list.RemoveAt(index);
    }

    private Order Map(OrderDto dto)
    {
        var culture = new CultureInfo("tr-TR");
        return new Order
        {
            Number = dto.Number,
            UserId = dto.UserId,
            CustomerName = dto.CustomerName,
            CustomerPhone = dto.CustomerPhone,
            DateText = dto.CreatedAt.ToString("d MMMM, HH:mm", culture),
            TimeText = dto.CreatedAt.ToString("HH:mm", culture),
            Summary = dto.Summary,
            Note = dto.Note,
            PaymentMethod = (PaymentMethod)dto.PaymentMethod,
            AddressTitle = dto.AddressTitle,
            AddressDetail = dto.AddressDetail,
            CancelReason = dto.CancelReason,
            Subtotal = dto.Subtotal,
            DeliveryFee = dto.DeliveryFee,
            Discount = dto.Discount,
            Total = dto.Total,
            Progress = dto.Progress,
            Status = (OrderStatus)dto.Status,
            CourierId = dto.CourierId,
            CourierName = dto.CourierName,
            FailReason = dto.FailReason,
            Items = dto.Items.Select(line => new OrderLine
            {
                ProductId = line.ProductId,
                Name = line.Name,
                Quantity = line.Quantity,
                Price = line.Price,
                ImageUrl = _api.MediaUrl(line.ImageUrl)
            }).ToList()
        };
    }
}
