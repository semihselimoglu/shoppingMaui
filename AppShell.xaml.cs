using ShoppingMaui.Views;

namespace ShoppingMaui
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            Routing.RegisterRoute("category", typeof(CategoryProductsPage));
            Routing.RegisterRoute("product", typeof(ProductDetailPage));
            Routing.RegisterRoute("order", typeof(OrderDetailPage));
            Routing.RegisterRoute("notifications", typeof(NotificationsPage));
            Routing.RegisterRoute("addresses", typeof(AddressesPage));
            Routing.RegisterRoute("address", typeof(AddressEditPage));
            Routing.RegisterRoute("profile", typeof(ProfileEditPage));
        }
    }
}
