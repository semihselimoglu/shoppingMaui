using ShoppingMaui.Api.Data;

namespace ShoppingMaui.Api.Services;

public static class StockOps
{
    public static bool TryEnsureHeld(AppDbContext db, OrderEntity entity, out string error)
    {
        error = string.Empty;
        if (entity.StockHeld)
            return true;

        if (!TryHold(db, entity.Lines, out error))
            return false;

        entity.StockHeld = true;
        return true;
    }

    public static void Release(AppDbContext db, OrderEntity entity)
    {
        if (!entity.StockHeld)
            return;

        foreach (var group in entity.Lines
            .Where(line => !string.IsNullOrWhiteSpace(line.ProductId))
            .GroupBy(line => line.ProductId))
        {
            var product = db.Products.FirstOrDefault(item => item.Id == group.Key);
            if (product is null)
                continue;

            product.Stock += group.Sum(line => line.Quantity);
            if (product.Stock > 0)
                product.IsActive = true;
        }

        entity.StockHeld = false;
    }

    public static bool TryHold(AppDbContext db, IEnumerable<OrderLineEntity> lines, out string error)
    {
        error = string.Empty;
        var groups = lines
            .Where(line => !string.IsNullOrWhiteSpace(line.ProductId))
            .GroupBy(line => line.ProductId)
            .Select(group => (Id: group.Key, Quantity: group.Sum(line => line.Quantity)))
            .ToList();

        foreach (var (id, quantity) in groups)
        {
            var product = db.Products.FirstOrDefault(item => item.Id == id);
            if (product is null)
            {
                error = "Siparişteki bir ürün artık katalogda yok.";
                return false;
            }

            if (product.Stock < quantity)
            {
                error = $"{product.Name} için yeterli stok yok (kalan: {product.Stock}).";
                return false;
            }
        }

        foreach (var (id, quantity) in groups)
        {
            var product = db.Products.First(item => item.Id == id);
            product.Stock -= quantity;
            if (product.Stock <= 0)
            {
                product.Stock = 0;
                product.IsActive = false;
            }
        }

        return true;
    }
}
