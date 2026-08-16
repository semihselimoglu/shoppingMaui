namespace ShoppingMaui.Data;

public class CategoryEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public string IconKey { get; set; } = "category";
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}
