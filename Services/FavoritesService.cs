using System.Collections.ObjectModel;
using ShoppingMaui.Models;

namespace ShoppingMaui.Services;

public class FavoritesService
{
    public ObservableCollection<Product> Items { get; } = [];

    public FavoritesService(ICatalogService catalog)
    {
        foreach (var product in catalog.GetFavoriteProducts())
            Items.Add(product);
    }

    public void Remove(Product product)
    {
        var match = Items.FirstOrDefault(item => item.Id == product.Id);
        if (match is not null)
            Items.Remove(match);
    }
}
