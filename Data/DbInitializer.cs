namespace ShoppingMaui.Data;

public static class DbInitializer
{
    public static void EnsureCreated(AppDbContext db)
    {
        db.Database.EnsureCreated();
    }
}
