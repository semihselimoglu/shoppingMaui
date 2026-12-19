using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.IdentityModel.Tokens;
using ShoppingMaui.Api;
using ShoppingMaui.Api.Data;
using ShoppingMaui.Api.Services;

AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

var connectionString = ReadConnectionString(builder.Configuration);
var usePostgres = IsConfigured(connectionString);
var sqlitePath = Path.Combine(builder.Environment.ContentRootPath, "api-dev.db");
builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (usePostgres)
        options.UseNpgsql(connectionString);
    else
        options.UseSqlite($"Data Source={sqlitePath}");
});
builder.Services.AddSingleton<TokenService>();

var jwtKey = TokenService.Secret(builder.Configuration);
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = "MahalleMarket",
            ValidAudience = "MahalleMarket",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("admin", policy => policy.RequireRole("admin"));
    options.AddPolicy("courier", policy => policy.RequireRole("courier"));
});

var app = builder.Build();
Directory.CreateDirectory(Path.Combine(app.Environment.ContentRootPath, "wwwroot", "uploads"));
app.UseCors();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    try
    {
        await EnsureSchemaAsync(db, usePostgres);
        app.Logger.LogInformation(
            usePostgres
                ? "Postgres bağlantısı kuruldu, tablolar hazır."
                : "Yerel SQLite geliştirme veritabanı hazır: {Path}",
            sqlitePath);
    }
    catch (Exception ex)
    {
        app.Logger.LogWarning(ex, "Veritabanı şeması oluşturulamadı: {Message}", Unwrap(ex));
    }
}

app.MapGet("/", () => Results.Ok(new
{
    name = "Mahalle Market API",
    health = "/api/health",
    database = "/api/health/db"
}));

app.MapGet("/api/health", () => Results.Ok(new
{
    ok = true,
    name = "Mahalle Market API"
}));

app.MapGet("/api/health/db", async (AppDbContext db) =>
{
    try
    {
        await EnsureSchemaAsync(db, usePostgres);
        var products = await db.Products.CountAsync();
        var users = await db.Users.CountAsync();
        var orders = await db.Orders.CountAsync();
        return Results.Ok(new
        {
            ok = true,
            provider = usePostgres ? "postgres" : "sqlite",
            products,
            users,
            orders
        });
    }
    catch (Exception ex)
    {
        return Results.Json(new { ok = false, message = Unwrap(ex) }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

app.MapMarketApi();
app.Run();

static async Task EnsureSchemaAsync(AppDbContext db, bool usePostgres)
{
    if (usePostgres)
    {
        if (!await HasAppTablesAsync(db))
            await db.GetService<IRelationalDatabaseCreator>().CreateTablesAsync();
    }
    else
    {
        await db.Database.EnsureCreatedAsync();
    }

    if (!await db.StoreSettings.AnyAsync(item => item.Id == 1))
    {
        db.StoreSettings.Add(new StoreSettingsEntity());
        await db.SaveChangesAsync();
    }

    if (!await db.Users.AnyAsync(item => item.IsAdmin))
    {
        var admin = new UserEntity
        {
            FullName = "Mahalle Admin",
            Phone = "05000000000",
            Email = "admin@mahalle.com",
            IsAdmin = true
        };
        admin.Password = PasswordService.Hash(admin, "Admin123!");
        db.Users.Add(admin);
        await db.SaveChangesAsync();
    }
}

static async Task<bool> HasAppTablesAsync(AppDbContext db)
{
    var connection = db.Database.GetDbConnection();
    var shouldClose = connection.State != System.Data.ConnectionState.Open;
    if (shouldClose)
        await db.Database.OpenConnectionAsync();

    try
    {
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT EXISTS (
              SELECT 1
              FROM information_schema.tables
              WHERE table_schema = 'public'
                AND table_name IN ('Products', 'products')
            )
            """;
        var result = await command.ExecuteScalarAsync();
        return result is true;
    }
    finally
    {
        if (shouldClose)
            await db.Database.CloseConnectionAsync();
    }
}

static string ReadConnectionString(IConfiguration configuration) =>
    configuration.GetConnectionString("Default")
    ?? configuration.GetConnectionString("DefaultConnection")
    ?? string.Empty;

static bool IsConfigured(string connectionString) =>
    !string.IsNullOrWhiteSpace(connectionString)
    && !connectionString.Contains("YOUR_PASSWORD", StringComparison.OrdinalIgnoreCase)
    && !connectionString.Contains("YOUR-PASSWORD", StringComparison.OrdinalIgnoreCase);

static string Unwrap(Exception ex)
{
    var current = ex;
    while (current.InnerException is not null)
        current = current.InnerException;
    return current.Message;
}
