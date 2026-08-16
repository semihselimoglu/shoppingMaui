using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.EntityFrameworkCore;
using ShoppingMaui.Data;
using ShoppingMaui.Models;

namespace ShoppingMaui.Services;

public partial class FavoritesService : ObservableObject
{
    private readonly IDbContextFactory<AppDbContext> _dbFactory;
    private readonly AuthService _auth;
    private readonly ICatalogService _catalog;

    public ObservableCollection<Product> Items { get; } = [];

    [ObservableProperty]
    public partial int Count { get; private set; }

    public FavoritesService(IDbContextFactory<AppDbContext> dbFactory, AuthService auth, ICatalogService catalog)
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

    public bool Contains(string productId) =>
        Items.Any(item => item.Id == productId);

    public void Toggle(Product product)
    {
        if (Contains(product.Id))
            Remove(product);
        else
            Add(product);
    }

    public void Add(Product product)
    {
        if (_auth.UserId is not int userId || Contains(product.Id))
            return;

        Items.Insert(0, product);
        using var db = _dbFactory.CreateDbContext();
        db.Favorites.Add(new FavoriteEntity
        {
            UserId = userId,
            ProductId = product.Id
        });
        db.SaveChanges();
        Count = Items.Count;
    }

    public void Remove(Product product)
    {
        if (_auth.UserId is not int userId)
            return;

        var match = Items.FirstOrDefault(item => item.Id == product.Id);
        if (match is not null)
            Items.Remove(match);

        using var db = _dbFactory.CreateDbContext();
        var rows = db.Favorites.Where(item => item.UserId == userId && item.ProductId == product.Id);
        db.Favorites.RemoveRange(rows);
        db.SaveChanges();
        Count = Items.Count;
    }

    private void Load()
    {
        Items.Clear();
        if (_auth.UserId is int userId)
        {
            using var db = _dbFactory.CreateDbContext();
            var ids = db.Favorites
                .AsNoTracking()
                .Where(item => item.UserId == userId)
                .Select(item => item.ProductId)
                .ToList();

            foreach (var id in ids)
            {
                var product = _catalog.GetProduct(id);
                if (product is not null)
                    Items.Add(product);
            }
        }

        Count = Items.Count;
    }
}
