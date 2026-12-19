using Microsoft.Extensions.Logging;
using ShoppingMaui.Services;
using ShoppingMaui.ViewModels;
using ShoppingMaui.Views;

namespace ShoppingMaui;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                fonts.AddFont("Inter-Variable.ttf", "Inter");
                fonts.AddFont("Montserrat-SemiBold.ttf", "MontserratSemiBold");
                fonts.AddFont("Montserrat-Bold.ttf", "MontserratBold");
                fonts.AddFont("MaterialIcons-Regular.ttf", "MaterialIcons");
            });

        builder.Services.AddSingleton<ShoppingMaui.Services.Api.MarketApi>();
        builder.Services.AddSingleton<ICatalogService, ApiCatalogService>();
        builder.Services.AddSingleton<CampaignService>();
        builder.Services.AddSingleton<StoreSettingsService>();
        builder.Services.AddSingleton<AuthService>();
        builder.Services.AddSingleton<CartService>();
        builder.Services.AddSingleton<AddressService>();
        builder.Services.AddSingleton<NotificationService>();
        builder.Services.AddSingleton<OrderService>();
        builder.Services.AddSingleton<FavoritesService>();
        builder.Services.AddSingleton<AdminAnalyticsService>();
        builder.Services.AddTransient<SplashViewModel>();
        builder.Services.AddTransient<SplashPage>();
        builder.Services.AddTransient<LoginViewModel>();
        builder.Services.AddTransient<LoginPage>();
        builder.Services.AddTransient<RegisterViewModel>();
        builder.Services.AddTransient<RegisterPage>();
        builder.Services.AddTransient<HomeViewModel>();
        builder.Services.AddTransient<HomePage>();
        builder.Services.AddTransient<FavoritesViewModel>();
        builder.Services.AddTransient<FavoritesPage>();
        builder.Services.AddTransient<AccountViewModel>();
        builder.Services.AddTransient<AccountPage>();
        builder.Services.AddTransient<OrdersViewModel>();
        builder.Services.AddTransient<OrdersPage>();
        builder.Services.AddTransient<CartViewModel>();
        builder.Services.AddTransient<CartPage>();
        builder.Services.AddTransient<CategoryProductsViewModel>();
        builder.Services.AddTransient<CategoryProductsPage>();
        builder.Services.AddTransient<ProductDetailViewModel>();
        builder.Services.AddTransient<ProductDetailPage>();
        builder.Services.AddTransient<OrderDetailViewModel>();
        builder.Services.AddTransient<OrderDetailPage>();
        builder.Services.AddTransient<NotificationsViewModel>();
        builder.Services.AddTransient<NotificationsPage>();
        builder.Services.AddTransient<AddressesViewModel>();
        builder.Services.AddTransient<AddressesPage>();
        builder.Services.AddTransient<AddressEditViewModel>();
        builder.Services.AddTransient<AddressEditPage>();
        builder.Services.AddTransient<AdminDashboardViewModel>();
        builder.Services.AddTransient<AdminDashboardPage>();
        builder.Services.AddTransient<AdminOrdersViewModel>();
        builder.Services.AddTransient<AdminOrdersPage>();
        builder.Services.AddTransient<AdminProductsViewModel>();
        builder.Services.AddTransient<AdminProductsPage>();
        builder.Services.AddTransient<AdminCategoriesViewModel>();
        builder.Services.AddTransient<AdminCategoriesPage>();
        builder.Services.AddTransient<AdminCustomersViewModel>();
        builder.Services.AddTransient<AdminCustomersPage>();
        builder.Services.AddTransient<AdminStockViewModel>();
        builder.Services.AddTransient<AdminStockPage>();
        builder.Services.AddTransient<AdminCampaignsViewModel>();
        builder.Services.AddTransient<AdminCampaignsPage>();
        builder.Services.AddTransient<AdminCouriersViewModel>();
        builder.Services.AddTransient<AdminCouriersPage>();
        builder.Services.AddTransient<AdminSettingsViewModel>();
        builder.Services.AddTransient<AdminSettingsPage>();
        builder.Services.AddTransient<AdminReportsViewModel>();
        builder.Services.AddTransient<AdminReportsPage>();
        builder.Services.AddTransient<ProfileEditViewModel>();
        builder.Services.AddTransient<ProfileEditPage>();
        builder.Services.AddTransient<CourierOrdersViewModel>();
        builder.Services.AddTransient<CourierOrdersPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
