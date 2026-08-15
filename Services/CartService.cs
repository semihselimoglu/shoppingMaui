using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using ShoppingMaui.Models;

namespace ShoppingMaui.Services;

public partial class CartService : ObservableObject
{
    public const decimal DeliveryFeeAmount = 29m;
    public const decimal WelcomeDiscountAmount = 20m;

    public ObservableCollection<CartLine> Lines { get; } = [];

    [ObservableProperty]
    public partial int Count { get; private set; }

    public decimal Subtotal => Lines.Sum(line => line.LineTotal);
    public decimal DeliveryFee => Lines.Count == 0 ? 0 : DeliveryFeeAmount;
    public decimal Discount => Lines.Count == 0 ? 0 : WelcomeDiscountAmount;
    public decimal Total => Math.Max(0, Subtotal + DeliveryFee - Discount);
    public bool HasItems => Lines.Count > 0;

    public int GetQuantity(string productId) =>
        Lines.FirstOrDefault(line => line.Product.Id == productId)?.Quantity ?? 0;

    public void Add(Product product)
    {
        var existing = Lines.FirstOrDefault(line => line.Product.Id == product.Id);
        if (existing is not null)
            existing.Quantity++;
        else
            Lines.Add(new CartLine { Product = product, Quantity = 1 });

        Recalculate();
    }

    public void Increment(Product product) => Add(product);

    public void Decrement(Product product)
    {
        var line = Lines.FirstOrDefault(item => item.Product.Id == product.Id);
        if (line is not null)
            Decrement(line);
    }

    public void Increment(CartLine line) => SetQuantity(line, line.Quantity + 1);

    public void Decrement(CartLine line) => SetQuantity(line, line.Quantity - 1);

    public void Clear()
    {
        Lines.Clear();
        Recalculate();
    }

    private void SetQuantity(CartLine line, int quantity)
    {
        if (!Lines.Contains(line))
            return;

        if (quantity <= 0)
            Lines.Remove(line);
        else
            line.Quantity = quantity;

        Recalculate();
    }

    private void Recalculate()
    {
        Count = Lines.Sum(line => line.Quantity);
        OnPropertyChanged(nameof(Subtotal));
        OnPropertyChanged(nameof(DeliveryFee));
        OnPropertyChanged(nameof(Discount));
        OnPropertyChanged(nameof(Total));
        OnPropertyChanged(nameof(HasItems));
    }
}
