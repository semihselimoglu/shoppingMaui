using ShoppingMaui.Models;

namespace ShoppingMaui.Services;

public interface ICatalogService
{
    PromoBanner GetBanner();
    IReadOnlyList<CategoryChip> GetChips();
    IReadOnlyList<Product> GetCampaignProducts();
    IReadOnlyList<Category> GetCategories();
    IReadOnlyList<Category> GetAllCategories();
    Category SaveCategory(Category category);
    void DeleteCategory(int id);
    void SetCategoryActive(int id, bool isActive);
    void MoveCategory(int id, int direction);
    IReadOnlyList<Product> GetFrequentProducts();
    IReadOnlyList<Product> GetFavoriteProducts();
    IReadOnlyList<Product> GetProductsByCategory(int categoryId);
    IReadOnlyList<Product> SearchProducts(string query);
    IReadOnlyList<Product> GetAllProducts();
    Product? GetProduct(string id);
    void SaveProduct(Product product);
    void DeleteProduct(string id);
    void SetProductActive(string id, bool isActive);
    void Invalidate();
}
