using ShoppingMaui.Models;

namespace ShoppingMaui.Services;

public class MockCatalogService : ICatalogService
{
    public PromoBanner GetBanner() => new()
    {
        Eyebrow = "Haftanın Fırsatı",
        Title = "Taze Meyvelerde %20 İndirim",
        ImageUrl = "https://images.unsplash.com/photo-1610832958506-aa56368176cf?w=1200&q=80"
    };

    public IReadOnlyList<CategoryChip> GetChips() =>
    [
        new() { Id = "kampanya", Name = "Kampanyalar", IsSelected = true },
        new() { Id = "sut", Name = "Süt Ürünleri" },
        new() { Id = "icecek", Name = "İçecek" },
        new() { Id = "temel", Name = "Temel Gıda" },
        new() { Id = "atistirma", Name = "Atıştırmalık" },
        new() { Id = "meyve", Name = "Meyve & Sebze" }
    ];

    public IReadOnlyList<Product> GetCampaignProducts() =>
    [
        new()
        {
            Id = "p1",
            Name = "Ezine İnek Peyniri",
            Unit = "500g",
            Price = 102,
            OriginalPrice = 120,
            Badge = "%15 İndirim",
            IsDiscountBadge = true,
            ImageUrl = "https://images.unsplash.com/photo-1486297678162-eb2a19b0a9d2?w=600&q=80"
        },
        new()
        {
            Id = "p2",
            Name = "Organik Günlük Süt",
            Unit = "1 L",
            Price = 38,
            Badge = "Taze",
            ImageUrl = "https://images.unsplash.com/photo-1563636619-e9143da7973b?w=600&q=80"
        },
        new()
        {
            Id = "p3",
            Name = "Köy Ekmeği",
            Unit = "400g",
            Price = 24,
            ImageUrl = "https://images.unsplash.com/photo-1509440159596-0249088772ff?w=600&q=80"
        },
        new()
        {
            Id = "p4",
            Name = "Salkım Domates",
            Unit = "1 kg",
            Price = 42.90m,
            Badge = "Taze",
            ImageUrl = "https://images.unsplash.com/photo-1546470427-227e7cef79d4?w=600&q=80"
        }
    ];

    public IReadOnlyList<Category> GetCategories() =>
    [
        new()
        {
            Id = 1,
            Name = "Meyve & Sebze",
            ImageUrl = "https://images.unsplash.com/photo-1619566636858-adf3ef46400b?w=400&q=80"
        },
        new()
        {
            Id = 2,
            Name = "Süt & Kahvaltı",
            ImageUrl = "https://images.unsplash.com/photo-1628088062854-d1870b4553da?w=400&q=80"
        },
        new()
        {
            Id = 3,
            Name = "Fırın",
            ImageUrl = "https://images.unsplash.com/photo-1509440159596-0249088772ff?w=400&q=80"
        },
        new()
        {
            Id = 4,
            Name = "İçecek",
            ImageUrl = "https://images.unsplash.com/photo-1548839140-29a749e1cf4d?w=400&q=80"
        }
    ];

    public IReadOnlyList<Product> GetFrequentProducts() =>
    [
        new()
        {
            Id = "f1",
            Name = "Dilimli Tost Ekmeği",
            Unit = "500g",
            Price = 24.50m,
            ImageUrl = "https://images.unsplash.com/photo-1598373182133-52452f7691ef?w=600&q=80"
        },
        new()
        {
            Id = "f2",
            Name = "Doğal Kaynak Suyu",
            Unit = "1.5 L",
            Price = 9.75m,
            ImageUrl = "https://images.unsplash.com/photo-1548839140-29a749e1cf4d?w=600&q=80"
        },
        new()
        {
            Id = "f3",
            Name = "Günlük Çiftlik Sütü",
            Unit = "1 L",
            Price = 32.50m,
            ImageUrl = "https://images.unsplash.com/photo-1563636619-e9143da7973b?w=600&q=80"
        }
    ];

    public IReadOnlyList<Product> GetFavoriteProducts() =>
    [
        new()
        {
            Id = "fav1",
            Name = "Günlük Çiftlik Sütü",
            Unit = "1 Litre",
            Price = 32.50m,
            ImageUrl = "https://images.unsplash.com/photo-1563636619-e9143da7973b?w=600&q=80"
        },
        new()
        {
            Id = "fav2",
            Name = "Taze Çilek",
            Unit = "500g Paket",
            Price = 65,
            Badge = "TAZE",
            ImageUrl = "https://images.unsplash.com/photo-1464965911861-746a04b4bca6?w=600&q=80"
        },
        new()
        {
            Id = "fav3",
            Name = "Ekşi Mayalı Köy Ekmeği",
            Unit = "1 Adet (Büyük)",
            Price = 45,
            ImageUrl = "https://images.unsplash.com/photo-1509440159596-0249088772ff?w=600&q=80"
        },
        new()
        {
            Id = "fav4",
            Name = "Yerli Muz",
            Unit = "1 Kg",
            Price = 51,
            OriginalPrice = 60,
            Badge = "%15 İNDİRİM",
            IsDiscountBadge = true,
            ImageUrl = "https://images.unsplash.com/photo-1571771894821-ce9b6c11b08e?w=600&q=80"
        }
    ];

    public IReadOnlyList<Product> GetProductsByCategory(int categoryId) => [];

    public IReadOnlyList<Product> SearchProducts(string query)
    {
        var term = query.Trim();
        if (term.Length == 0)
            return [];

        return GetCampaignProducts()
            .Concat(GetFrequentProducts())
            .Concat(GetFavoriteProducts())
            .DistinctBy(item => item.Id)
            .Where(item =>
                item.Name.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
                item.Unit.Contains(term, StringComparison.CurrentCultureIgnoreCase))
            .ToList();
    }

    public IReadOnlyList<Order> GetOrders() => [];
}
