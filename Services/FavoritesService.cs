using System.Collections.ObjectModel;
using Microsoft.EntityFrameworkCore;
using ShoppingMaui.Data;
using ShoppingMaui.Models;

namespace ShoppingMaui.Services;

public class FavoritesService
{
    private readonly IDbContextFactory<AppDbContext> _dbFactory;
    private readonly AuthService _auth;
    private readonly ICatalogService _catalog;

    public ObservableCollection<Product> Items { get; } = [];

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
    }

    private void Load()
    {
        Items.Clear();
        if (_auth.UserId is not int userId)
            return;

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
}
