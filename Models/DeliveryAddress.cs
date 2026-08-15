using CommunityToolkit.Mvvm.ComponentModel;

namespace ShoppingMaui.Models;

public partial class DeliveryAddress : ObservableObject
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");

    [ObservableProperty]
    public partial string Title { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Detail { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsDefault { get; set; }

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    public string Summary => string.IsNullOrWhiteSpace(Title)
        ? Detail
        : $"{Title} • {Detail}";

    partial void OnTitleChanged(string value) => OnPropertyChanged(nameof(Summary));
    partial void OnDetailChanged(string value) => OnPropertyChanged(nameof(Summary));
}
