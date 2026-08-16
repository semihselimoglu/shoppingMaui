using CommunityToolkit.Mvvm.ComponentModel;

namespace ShoppingMaui.Helpers;

public partial class CategoryIconOption : ObservableObject
{
    public string Key { get; init; } = "category";
    public string Glyph { get; init; } = MaterialIcons.Category;

    [ObservableProperty]
    public partial bool IsSelected { get; set; }
}

public static class CategoryIcons
{
    public static IReadOnlyList<(string Key, string Glyph)> All { get; } =
    [
        ("category", MaterialIcons.Category),
        ("local_offer", MaterialIcons.LocalOffer),
        ("bakery", MaterialIcons.BakeryDining),
        ("icecream", MaterialIcons.Icecream),
        ("egg", MaterialIcons.Egg),
        ("liquor", MaterialIcons.Liquor),
        ("water", MaterialIcons.WaterDrop),
        ("drink", MaterialIcons.LocalDrink),
        ("meal", MaterialIcons.SetMeal),
        ("coffee", MaterialIcons.Coffee),
        ("kitchen", MaterialIcons.Kitchen),
        ("spa", MaterialIcons.Spa),
        ("clean", MaterialIcons.CleaningServices),
        ("store", MaterialIcons.Store)
    ];

    public static string Glyph(string? key)
    {
        var match = All.FirstOrDefault(item => item.Key == key);
        return string.IsNullOrWhiteSpace(match.Glyph) ? MaterialIcons.Category : match.Glyph;
    }

    public static IEnumerable<CategoryIconOption> Options(string? selectedKey) =>
        All.Select(item => new CategoryIconOption
        {
            Key = item.Key,
            Glyph = item.Glyph,
            IsSelected = item.Key == (string.IsNullOrWhiteSpace(selectedKey) ? "category" : selectedKey)
        });
}
