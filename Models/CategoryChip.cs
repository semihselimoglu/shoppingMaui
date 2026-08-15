using CommunityToolkit.Mvvm.ComponentModel;

namespace ShoppingMaui.Models;

public partial class CategoryChip : ObservableObject
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public int? CategoryId { get; init; }
    public bool IsCampaigns { get; init; }

    [ObservableProperty]
    public partial bool IsSelected { get; set; }
}
