namespace ShoppingMaui.Models;

public class Category
{
    public int Id { get; init; } = 0;
    public string Name { get; init; } = string.Empty;
    public string ImageUrl { get; init; } = string.Empty;
    public string IconKey { get; init; } = "category";
    public int SortOrder { get; init; }
    public bool IsActive { get; init; } = true;
    public int ProductCount { get; init; }

    public string IconGlyph => Helpers.CategoryIcons.Glyph(IconKey);
    public string ProductCountText => ProductCount.ToString();
    public bool HasImage => !string.IsNullOrWhiteSpace(ImageUrl);
    public bool ShowIcon => !HasImage;
}
