using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShoppingMaui.Models;
using ShoppingMaui.Services;

namespace ShoppingMaui.ViewModels;

public partial class NotificationsViewModel : ObservableObject
{
    private readonly NotificationService _notifications;

    public ObservableCollection<AppNotification> Items => _notifications.Items;
    public bool IsEmpty => Items.Count == 0;
    public bool HasItems => Items.Count > 0;

    public NotificationsViewModel(NotificationService notifications)
    {
        _notifications = notifications;
        Items.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(IsEmpty));
            OnPropertyChanged(nameof(HasItems));
        };
    }

    public void MarkAllRead() => _notifications.MarkAllRead();

    [RelayCommand]
    private static Task GoBack() => Shell.Current.GoToAsync("..");

    [RelayCommand]
    private async Task Open(AppNotification? notification)
    {
        if (notification is null)
            return;

        notification.IsRead = true;
        _notifications.MarkAllRead();

        if (notification.HasOrder)
        {
            await Shell.Current.GoToAsync($"order?number={Uri.EscapeDataString(notification.OrderNumber!)}");
            return;
        }

        if (notification.Kind == NotificationKind.Campaign)
            await Shell.Current.GoToAsync($"category?title={Uri.EscapeDataString("Kampanyalar")}&campaigns=1");
    }
}
