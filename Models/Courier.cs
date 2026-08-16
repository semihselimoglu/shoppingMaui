namespace ShoppingMaui.Models;

public class Courier
{
    public int Id { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string Phone { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;

    public string PickerLabel => string.IsNullOrWhiteSpace(Phone)
        ? FullName
        : $"{FullName}  ·  {Phone}";
}
