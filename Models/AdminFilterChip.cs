using CommunityToolkit.Mvvm.ComponentModel;

namespace ShoppingMaui.Models;

public partial class AdminFilterChip : ObservableObject
{
    public string Key { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;

    [ObservableProperty]
    public partial int Count { get; set; }

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    public string Label => $"{Title} ({Count})";

    partial void OnCountChanged(int value) => OnPropertyChanged(nameof(Label));
}
