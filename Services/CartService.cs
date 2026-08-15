using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.EntityFrameworkCore;
using ShoppingMaui.Data;
using ShoppingMaui.Models;

namespace ShoppingMaui.Services;

public partial class CartService : ObservableObject
{
    public const decimal DeliveryFeeAmount = 29m;
    public const decimal WelcomeDiscountAmount = 20m;

    private readonly IDbContextFactory<AppDbContext> _dbFactory;
    private readonly AuthService _auth;
    private readonly ICatalogService _catalog;
    private bool _suppressPersist;

    public ObservableCollection<CartLine> Lines { get; } = [];

    [ObservableProperty]
    public partial int Count { get; private set; }

    public decimal Subtotal => Lines.Sum(line => line.LineTotal);
    public decimal DeliveryFee => Lines.Count == 0 ? 0 : DeliveryFeeAmount;
    public decimal Discount => Lines.Count == 0 ? 0 : WelcomeDiscountAmount;
    public decimal Total => Math.Max(0, Subtotal + DeliveryFee - Discount);
    public bool HasItems => Lines.Count > 0;

    public CartService(IDbContextFactory<AppDbContext> dbFactory, AuthService auth, ICatalogService catalog)
    {
        _dbFactory = dbFactory;
        _auth = auth;
        _catalog = catalog;
        _auth.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(AuthService.UserId) or null)
                Load();
        };
        Load();
    }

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

    private void Load()
    {
        _suppressPersist = true;
        Lines.Clear();

        if (_auth.UserId is int userId)
        {
            using var db = _dbFactory.CreateDbContext();
            var rows = db.CartLines
                .AsNoTracking()
                .Where(item => item.UserId == userId)
                .ToList();

            foreach (var row in rows)
            {
                var product = _catalog.GetProduct(row.ProductId);
                if (product is null)
                    continue;

                Lines.Add(new CartLine { Product = product, Quantity = row.Quantity });
            }
        }

        Recalculate();
        _suppressPersist = false;
    }

    private void Recalculate()
    {
        Count = Lines.Sum(line => line.Quantity);
        OnPropertyChanged(nameof(Subtotal));
        OnPropertyChanged(nameof(DeliveryFee));
        OnPropertyChanged(nameof(Discount));
        OnPropertyChanged(nameof(Total));
        OnPropertyChanged(nameof(HasItems));
        Persist();
    }

    private void Persist()
    {
        if (_suppressPersist || _auth.UserId is not int userId)
            return;

        using var db = _dbFactory.CreateDbContext();
        db.CartLines.RemoveRange(db.CartLines.Where(item => item.UserId == userId));
        foreach (var line in Lines)
        {
            db.CartLines.Add(new CartLineEntity
            {
                UserId = userId,
                ProductId = line.Product.Id,
                Quantity = line.Quantity
            });
        }

        db.SaveChanges();
    }
}
