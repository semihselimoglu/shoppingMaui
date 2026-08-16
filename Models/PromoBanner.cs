namespace ShoppingMaui.Models;

public class PromoBanner
{
    public string Eyebrow { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string ImageUrl { get; init; } = string.Empty;
    public bool HasImage => !string.IsNullOrWhiteSpace(ImageUrl);
}
