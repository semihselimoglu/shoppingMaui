using ShoppingMaui.Services;

namespace ShoppingMaui.Controls;

public partial class NotificationBell : ContentView
{
    public static readonly BindableProperty UseHomeStyleProperty =
        BindableProperty.Create(nameof(UseHomeStyle), typeof(bool), typeof(NotificationBell), true);

    public bool UseHomeStyle
    {
        get => (bool)GetValue(UseHomeStyleProperty);
        set => SetValue(UseHomeStyleProperty, value);
    }

    private NotificationService? _notifications;

    public NotificationBell()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object? sender, EventArgs e)
    {
        ApplyStyle();
        _notifications = IPlatformApplication.Current?.Services.GetService<NotificationService>();
        if (_notifications is null)
            return;

        UpdateCount(_notifications.UnreadCount);
        _notifications.PropertyChanged += OnNotificationsChanged;
    }

    private void OnUnloaded(object? sender, EventArgs e)
    {
        if (_notifications is not null)
            _notifications.PropertyChanged -= OnNotificationsChanged;
    }

    private void OnNotificationsChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(NotificationService.UnreadCount) && _notifications is not null)
            MainThread.BeginInvokeOnMainThread(() => UpdateCount(_notifications.UnreadCount));
    }

    private void ApplyStyle()
    {
        if (UseHomeStyle)
            return;

        IconBackground.BackgroundColor = Colors.Transparent;
        Icon.TextColor = (Color)Application.Current!.Resources["OnSurfaceVariant"];
    }

    private void UpdateCount(int count)
    {
        CountBadge.IsVisible = count > 0;
        CountLabel.Text = count > 9 ? "9+" : count.ToString();
    }

    private static async void OnTapped(object? sender, TappedEventArgs e)
    {
        if (Shell.Current is null)
            return;

        await Shell.Current.GoToAsync("notifications");
    }
}
