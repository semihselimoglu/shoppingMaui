namespace ShoppingMaui.Models;

public class AccountMenuItem
{
    public string Key { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Icon { get; init; } = string.Empty;
    public bool IsDestructive { get; init; }
    public bool ShowDivider { get; init; } = true;
}
