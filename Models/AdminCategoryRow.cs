using CommunityToolkit.Mvvm.ComponentModel;
using ShoppingMaui.Helpers;

namespace ShoppingMaui.Models;

public partial class AdminCategoryRow : ObservableObject
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string ImageUrl { get; init; } = string.Empty;
    public string IconKey { get; init; } = "category";
    public string IconGlyph { get; init; } = MaterialIcons.Category;
    public int ProductCount { get; init; }
    public int SortOrder { get; init; }

    [ObservableProperty]
    public partial bool IsActive { get; set; } = true;

    [ObservableProperty]
    public partial bool CanMoveUp { get; set; }

    [ObservableProperty]
    public partial bool CanMoveDown { get; set; }

    public string ProductCountText => ProductCount.ToString();
    public string SortText => SortOrder.ToString();
    public bool IsOffer => IconKey == "local_offer";

    public static AdminCategoryRow From(Category category) => new()
    {
        Id = category.Id,
        Name = category.Name,
        ImageUrl = category.ImageUrl,
        IconKey = category.IconKey,
        IconGlyph = category.IconGlyph,
        ProductCount = category.ProductCount,
        SortOrder = category.SortOrder,
        IsActive = category.IsActive
    };
}
