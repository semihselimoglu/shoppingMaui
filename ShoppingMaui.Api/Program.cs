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
builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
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
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

if (IsConfigured(connectionString))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    try
    {
        await EnsureSchemaAsync(db);
        app.Logger.LogInformation("Postgres bağlantısı kuruldu, tablolar hazır.");
    }
    catch (Exception ex)
    {
        app.Logger.LogWarning(ex, "Postgres şeması oluşturulamadı: {Message}", Unwrap(ex));
    }
}
else
{
    app.Logger.LogWarning("Connection string eksik veya şifre hâlâ YOUR-PASSWORD.");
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
    if (!IsConfigured(connectionString))
    {
        return Results.Json(new
        {
            ok = false,
            message = "Connection string eksik."
        }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }

    try
    {
        await EnsureSchemaAsync(db);
        var products = await db.Products.CountAsync();
        var users = await db.Users.CountAsync();
        var orders = await db.Orders.CountAsync();
        return Results.Ok(new { ok = true, products, users, orders });
    }
    catch (Exception ex)
    {
        return Results.Json(new { ok = false, message = Unwrap(ex) }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

app.MapMarketApi();
app.Run();

static async Task EnsureSchemaAsync(AppDbContext db)
{
    if (!await HasAppTablesAsync(db))
        await db.GetService<IRelationalDatabaseCreator>().CreateTablesAsync();

    if (!await db.StoreSettings.AnyAsync(item => item.Id == 1))
    {
        db.StoreSettings.Add(new StoreSettingsEntity());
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
