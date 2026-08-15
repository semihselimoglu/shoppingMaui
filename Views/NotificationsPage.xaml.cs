using ShoppingMaui.ViewModels;

namespace ShoppingMaui.Views;

public partial class NotificationsPage : ContentPage
{
    public NotificationsPage()
        : this(IPlatformApplication.Current!.Services.GetRequiredService<NotificationsViewModel>())
    {
    }

    public NotificationsPage(NotificationsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is NotificationsViewModel viewModel)
            viewModel.MarkAllRead();
    }
}
