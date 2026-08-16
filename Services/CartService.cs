using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.EntityFrameworkCore;
using ShoppingMaui.Data;
using ShoppingMaui.Models;

namespace ShoppingMaui.Services;

public partial class CartService : ObservableObject
{
    public const decimal DeliveryFeeAmount = 29m;

    private readonly IDbContextFactory<AppDbContext> _dbFactory;
    private readonly AuthService _auth;
    private readonly ICatalogService _catalog;
    private readonly CampaignService _campaigns;
    private bool _suppressPersist;
    private string _couponCode = string.Empty;
    private decimal _discount;

    public ObservableCollection<CartLine> Lines { get; } = [];

    [ObservableProperty]
    public partial int Count { get; private set; }

    public decimal Subtotal => Lines.Sum(line => line.LineTotal);
    public decimal DeliveryFee => Lines.Count == 0 ? 0 : DeliveryFeeAmount;
    public decimal Discount => _discount;
    public string AppliedCouponCode => _couponCode;
    public bool HasCoupon => _couponCode.Length > 0;
    public decimal Total => Math.Max(0, Subtotal + DeliveryFee - Discount);
    public bool HasItems => Lines.Count > 0;

    public CartService(
        IDbContextFactory<AppDbContext> dbFactory,
        AuthService auth,
        ICatalogService catalog,
        CampaignService campaigns)
    {
        _dbFactory = dbFactory;
        _auth = auth;
        _catalog = catalog;
        _campaigns = campaigns;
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
        ClearCoupon();
        Recalculate();
    }

    public bool TryApplyCoupon(string code, out string error)
    {
        error = string.Empty;
        if (Lines.Count == 0)
        {
            error = "Kupon uygulamak için sepete ürün ekleyin.";
            return false;
        }

        var coupon = _campaigns.FindActiveCoupon(code);
        if (coupon is null)
        {
            error = "Kupon kodu geçersiz veya süresi dolmuş.";
            return false;
        }

        _couponCode = coupon.CouponCode;
        SaveCoupon();
        Recalculate();
        return true;
    }

    public void ClearCoupon()
    {
        _couponCode = string.Empty;
        SaveCoupon();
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

        RestoreCoupon();
        Recalculate();
        _suppressPersist = false;
    }

    private void Recalculate()
    {
        RefreshDiscount();
        Count = Lines.Sum(line => line.Quantity);
        OnPropertyChanged(nameof(Subtotal));
        OnPropertyChanged(nameof(DeliveryFee));
        OnPropertyChanged(nameof(Discount));
        OnPropertyChanged(nameof(AppliedCouponCode));
        OnPropertyChanged(nameof(HasCoupon));
        OnPropertyChanged(nameof(Total));
        OnPropertyChanged(nameof(HasItems));
        Persist();
    }

    private void RefreshDiscount()
    {
        if (_couponCode.Length == 0 || Lines.Count == 0)
        {
            _discount = 0;
            return;
        }

        var coupon = _campaigns.FindActiveCoupon(_couponCode);
        if (coupon is null)
        {
            _couponCode = string.Empty;
            _discount = 0;
            SaveCoupon();
            return;
        }

        _couponCode = coupon.CouponCode;
        _discount = decimal.Round(Subtotal * coupon.Percent / 100m, 2);
        if (_discount > Subtotal)
            _discount = Subtotal;
    }

    private string CouponKey => $"cart_coupon_{_auth.UserId ?? 0}";

    private void RestoreCoupon()
    {
        _couponCode = _auth.UserId is null
            ? string.Empty
            : Preferences.Default.Get(CouponKey, string.Empty);
    }

    private void SaveCoupon()
    {
        if (_auth.UserId is null)
            return;

        if (_couponCode.Length == 0)
            Preferences.Default.Remove(CouponKey);
        else
            Preferences.Default.Set(CouponKey, _couponCode);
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
