using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using ShoppingMaui.Helpers;
using ShoppingMaui.Models;
using ShoppingMaui.Services.Api;

namespace ShoppingMaui.Services;

public partial class CartService : ObservableObject
{
    private readonly MarketApi _api;
    private readonly AuthService _auth;
    private readonly ICatalogService _catalog;
    private readonly CampaignService _campaigns;
    private readonly StoreSettingsService _settings;
    private readonly object _persistGate = new();
    private CancellationTokenSource? _persistCts;
    private bool _suppressPersist;
    private string _couponCode = string.Empty;
    private decimal _couponPercent;
    private decimal _discount;

    public ObservableCollection<CartLine> Lines { get; } = [];

    [ObservableProperty]
    public partial int Count { get; private set; }

    public decimal Subtotal => Lines.Sum(line => line.LineTotal);
    public decimal EligibleSubtotal => Lines
        .Where(line => !line.Product.ExcludeFromMinCart)
        .Sum(line => line.LineTotal);
    public decimal DeliveryFee => Lines.Count == 0 ? 0 : _settings.Current.DeliveryFee;
    public decimal Discount => _discount;
    public string AppliedCouponCode => _couponCode;
    public bool HasCoupon => _couponCode.Length > 0;
    public decimal Total => Math.Max(0, Subtotal + DeliveryFee - Discount);
    public bool HasItems => Lines.Count > 0;
    public decimal MinCartAmount => _settings.Current.MinCartAmount;
    public decimal MinCartRemaining => Math.Max(0, MinCartAmount - EligibleSubtotal);
    public bool MeetsMinCart => MinCartRemaining <= 0;
    public bool IsStoreOpen => _settings.Current.IsOpenNow;
    public string StoreHoursText => _settings.Current.HoursText;

    public CartService(
        MarketApi api,
        AuthService auth,
        ICatalogService catalog,
        CampaignService campaigns,
        StoreSettingsService settings)
    {
        _api = api;
        _auth = auth;
        _catalog = catalog;
        _campaigns = campaigns;
        _settings = settings;
        _auth.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(AuthService.UserId) or null)
                _ = Task.Run(Load);
        };
        _settings.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(StoreSettingsService.Current) or null)
                UiThread.Invoke(Recalculate);
        };
        _ = Task.Run(Load);
    }

    public int GetQuantity(string productId) =>
        Lines.FirstOrDefault(line => line.Product.Id == productId)?.Quantity ?? 0;

    public bool TryAdd(Product product, out string error)
    {
        error = string.Empty;
        if (product.Stock <= 0)
        {
            error = "Bu ürün tükendi.";
            return false;
        }

        if (!product.IsActive)
        {
            error = "Bu ürün satışta değil.";
            return false;
        }

        var existing = Lines.FirstOrDefault(line => line.Product.Id == product.Id);
        var quantity = existing?.Quantity ?? 0;
        if (quantity >= product.Stock)
        {
            error = $"Stokta {product.Stock} {product.Unit} kaldı.";
            return false;
        }

        if (existing is not null)
            existing.Quantity++;
        else
            Lines.Add(new CartLine { Product = product, Quantity = 1 });

        Recalculate();
        return true;
    }

    public void Add(Product product) => TryAdd(product, out _);

    public void Increment(Product product) => TryAdd(product, out _);

    public bool TryIncrement(CartLine line, out string error)
    {
        error = string.Empty;
        if (!Lines.Contains(line))
            return false;

        return TryAdd(line.Product, out error);
    }

    public void Decrement(Product product)
    {
        var line = Lines.FirstOrDefault(item => item.Product.Id == product.Id);
        if (line is not null)
            Decrement(line);
    }

    public void Increment(CartLine line) => TryIncrement(line, out _);

    public void Decrement(CartLine line) => SetQuantity(line, line.Quantity - 1);

    public void Clear()
    {
        Lines.Clear();
        ClearCoupon();
        Recalculate();
    }

    public void Reload() => _ = Task.Run(Load);

    public async Task SyncWithCatalogAsync()
    {
        var snapshot = Lines.ToList();
        var liveItems = await Task.Run(() =>
            snapshot.Select(line => (Line: line, Live: _catalog.GetProduct(line.Product.Id))).ToList());

        _suppressPersist = true;
        foreach (var (line, live) in liveItems)
        {
            if (!Lines.Contains(line))
                continue;

            if (live is null || live.Stock <= 0 || !live.IsActive)
            {
                Lines.Remove(line);
                continue;
            }

            var quantity = Math.Min(line.Quantity, live.Stock);
            var index = Lines.IndexOf(line);
            if (index >= 0)
                Lines[index] = new CartLine { Product = live, Quantity = quantity };
        }

        Recalculate();
        _suppressPersist = false;
        Persist();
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
        _couponPercent = coupon.Percent;
        SaveCoupon();
        Recalculate();
        return true;
    }

    public void ClearCoupon()
    {
        _couponCode = string.Empty;
        _couponPercent = 0;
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
        var mapped = new List<CartLine>();
        if (_auth.UserId is not null)
        {
            var cart = _api.Get<CartDto>("api/cart");
            foreach (var row in cart?.Items ?? [])
            {
                var product = row.Product is not null
                    ? MapProduct(row.Product)
                    : _catalog.GetProduct(row.ProductId);
                if (product is null || product.Stock <= 0 || !product.IsActive)
                    continue;

                mapped.Add(new CartLine
                {
                    Product = product,
                    Quantity = Math.Min(row.Quantity, product.Stock)
                });
            }
        }

        UiThread.Invoke(() =>
        {
            _suppressPersist = true;
            Lines.Clear();
            foreach (var line in mapped)
                Lines.Add(line);

            RestoreCoupon();
            Recalculate();
            _suppressPersist = false;
        });
    }

    private void Recalculate()
    {
        RefreshDiscount();
        Count = Lines.Sum(line => line.Quantity);
        OnPropertyChanged(nameof(Subtotal));
        OnPropertyChanged(nameof(EligibleSubtotal));
        OnPropertyChanged(nameof(DeliveryFee));
        OnPropertyChanged(nameof(Discount));
        OnPropertyChanged(nameof(AppliedCouponCode));
        OnPropertyChanged(nameof(HasCoupon));
        OnPropertyChanged(nameof(Total));
        OnPropertyChanged(nameof(HasItems));
        OnPropertyChanged(nameof(MinCartAmount));
        OnPropertyChanged(nameof(MinCartRemaining));
        OnPropertyChanged(nameof(MeetsMinCart));
        OnPropertyChanged(nameof(IsStoreOpen));
        OnPropertyChanged(nameof(StoreHoursText));
        Persist();
    }

    private void RefreshDiscount()
    {
        if (_couponCode.Length == 0 || Lines.Count == 0)
        {
            _discount = 0;
            return;
        }

        if (_couponPercent <= 0)
        {
            var coupon = _campaigns.FindActiveCoupon(_couponCode);
            if (coupon is null)
            {
                _couponCode = string.Empty;
                _couponPercent = 0;
                _discount = 0;
                SaveCoupon();
                return;
            }

            _couponCode = coupon.CouponCode;
            _couponPercent = coupon.Percent;
        }

        _discount = decimal.Round(Subtotal * _couponPercent / 100m, 2);
        if (_discount > Subtotal)
            _discount = Subtotal;
    }

    private string CouponKey => $"cart_coupon_{_auth.UserId ?? 0}";

    private void RestoreCoupon()
    {
        _couponCode = _auth.UserId is null
            ? string.Empty
            : Preferences.Default.Get(CouponKey, string.Empty);
        _couponPercent = 0;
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
        if (_suppressPersist || _auth.UserId is null)
            return;

        var payload = new CartDto
        {
            Items = Lines.Select(line => new CartItemDto
            {
                ProductId = line.Product.Id,
                Quantity = line.Quantity
            }).ToList()
        };

        CancellationToken token;
        lock (_persistGate)
        {
            _persistCts?.Cancel();
            _persistCts = new CancellationTokenSource();
            token = _persistCts.Token;
        }

        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(350, token);
                if (!token.IsCancellationRequested)
                    await _api.PutAsync("api/cart", payload, token);
            }
            catch (OperationCanceledException)
            {
            }
        }, token);
    }

    private Product MapProduct(ProductDto item) => new()
    {
        Id = item.Id,
        CategoryId = item.CategoryId,
        CategoryName = item.CategoryName,
        Name = item.Name,
        Description = item.Description,
        Sku = item.Sku,
        Unit = item.Unit,
        Price = item.Price,
        OriginalPrice = item.OriginalPrice,
        ImageUrl = _api.MediaUrl(item.ImageUrl),
        Badge = item.Badge,
        IsDiscountBadge = item.IsDiscountBadge,
        Stock = item.Stock,
        IsActive = item.IsActive,
        ExcludeFromMinCart = item.ExcludeFromMinCart
    };
}
