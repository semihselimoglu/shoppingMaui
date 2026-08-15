using ShoppingMaui.Views;

namespace ShoppingMaui
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            Routing.RegisterRoute("category", typeof(CategoryProductsPage));
            Routing.RegisterRoute("order", typeof(OrderDetailPage));
            Routing.RegisterRoute("notifications", typeof(NotificationsPage));
        }
    }
}
