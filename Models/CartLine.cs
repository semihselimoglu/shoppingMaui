using CommunityToolkit.Mvvm.ComponentModel;

namespace ShoppingMaui.Models;

public partial class CartLine : ObservableObject
{
    public required Product Product { get; init; }

    [ObservableProperty]
    public partial int Quantity { get; set; } = 1;

    public string Name => Product.Name;
    public string ImageUrl => Product.ImageUrl;
    public string PriceText => Product.PriceText;
    public decimal LineTotal => Product.Price * Quantity;

    partial void OnQuantityChanged(int value) => OnPropertyChanged(nameof(LineTotal));
}
