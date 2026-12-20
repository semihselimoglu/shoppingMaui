using System.Globalization;
using System.Linq.Expressions;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using ShoppingMaui.Api.Contracts;
using ShoppingMaui.Api.Data;
using ShoppingMaui.Api.Services;

namespace ShoppingMaui.Api;

public static class ApiEndpoints
{
    public static void MapMarketApi(this WebApplication app)
    {
        var api = app.MapGroup("/api");

        api.MapPost("/auth/login", Login);
        api.MapPost("/auth/register", Register);
        api.MapGet("/auth/me", Me).RequireAuthorization();
        api.MapPut("/auth/profile", UpdateProfile).RequireAuthorization();
        api.MapPut("/auth/password", ChangePassword).RequireAuthorization();
        api.MapPut("/auth/address/{id:int}", SelectAddress).RequireAuthorization();

        api.MapGet("/catalog/banner", GetBanner);
        api.MapGet("/catalog/categories", GetCategories);
        api.MapGet("/catalog/categories/all", GetAllCategories).RequireAuthorization();
        api.MapPost("/catalog/categories", SaveCategory).RequireAuthorization("admin");
        api.MapDelete("/catalog/categories/{id:int}", DeleteCategory).RequireAuthorization("admin");
        api.MapPost("/catalog/categories/{id:int}/active", SetCategoryActive).RequireAuthorization("admin");
        api.MapPost("/catalog/categories/{id:int}/move/{direction:int}", MoveCategory).RequireAuthorization("admin");
        api.MapGet("/catalog/products", GetShopProducts);
        api.MapGet("/catalog/products/all", GetAllProducts).RequireAuthorization();
        api.MapGet("/catalog/products/{id}", GetProduct);
        api.MapPost("/catalog/products", SaveProduct).RequireAuthorization("admin");
        api.MapDelete("/catalog/products/{id}", DeleteProduct).RequireAuthorization("admin");
        api.MapPost("/catalog/products/{id}/active", SetProductActive).RequireAuthorization("admin");
        api.MapPost("/catalog/products/{id}/stock", SetProductStock).RequireAuthorization("admin");

        api.MapGet("/settings", GetSettings);
        api.MapPut("/settings", SaveSettings).RequireAuthorization("admin");

        api.MapGet("/addresses", ListAddresses).RequireAuthorization();
        api.MapPost("/addresses", UpsertAddress).RequireAuthorization();
        api.MapDelete("/addresses/{id:int}", DeleteAddress).RequireAuthorization();
        api.MapPost("/addresses/{id:int}/default", SetDefaultAddress).RequireAuthorization();

        api.MapGet("/cart", GetCart).RequireAuthorization();
        api.MapPut("/cart", SaveCart).RequireAuthorization();

        api.MapGet("/orders", MyOrders).RequireAuthorization();
        api.MapGet("/orders/all", AllOrders).RequireAuthorization("admin");
        api.MapGet("/orders/courier", CourierOrders).RequireAuthorization("courier");
        api.MapPost("/orders", PlaceOrder).RequireAuthorization();
        api.MapPost("/orders/{number}/cancel", CancelOrder).RequireAuthorization();
        api.MapPost("/orders/{number}/status", AdminStatus).RequireAuthorization("admin");
        api.MapPost("/orders/{number}/dispatch", Dispatch).RequireAuthorization("admin");
        api.MapPost("/orders/{number}/delivered", MarkDelivered).RequireAuthorization();
        api.MapPost("/orders/{number}/failed", MarkFailed).RequireAuthorization("courier");

        api.MapGet("/couriers", ListCouriers).RequireAuthorization("admin");
        api.MapPost("/couriers", CreateCourier).RequireAuthorization("admin");
        api.MapPut("/couriers/{id:int}", UpdateCourier).RequireAuthorization("admin");
        api.MapDelete("/couriers/{id:int}", DeleteCourier).RequireAuthorization("admin");

        api.MapGet("/favorites", ListFavorites).RequireAuthorization();
        api.MapPost("/favorites/{productId}", AddFavorite).RequireAuthorization();
        api.MapDelete("/favorites/{productId}", RemoveFavorite).RequireAuthorization();

        api.MapGet("/notifications", ListNotifications).RequireAuthorization();
        api.MapPost("/notifications/read-all", MarkAllNotificationsRead).RequireAuthorization();
        api.MapPost("/notifications/broadcast", NotifyCustomersBroadcast).RequireAuthorization("admin");

        api.MapGet("/campaigns", ListCampaigns).RequireAuthorization("admin");
        api.MapPost("/campaigns", SaveCampaign).RequireAuthorization("admin");
        api.MapDelete("/campaigns/{id:int}", DeleteCampaign).RequireAuthorization("admin");
        api.MapGet("/campaigns/coupon/{code}", ValidateCoupon);

        api.MapGet("/banners", ListBanners).RequireAuthorization("admin");
        api.MapPost("/banners", SaveBanner).RequireAuthorization("admin");
        api.MapDelete("/banners/{id:int}", DeleteBanner).RequireAuthorization("admin");
        api.MapPost("/banners/{id:int}/activate", ActivateBanner).RequireAuthorization("admin");

        api.MapGet("/broadcasts", ListBroadcasts).RequireAuthorization("admin");
        api.MapPost("/broadcasts", CreateBroadcast).RequireAuthorization("admin");

        api.MapPost("/uploads", UploadImage).RequireAuthorization("admin").DisableAntiforgery();

        api.MapGet("/admin/dashboard", GetAdminDashboard).RequireAuthorization("admin");
        api.MapGet("/admin/customers", GetAdminCustomers).RequireAuthorization("admin");
        api.MapGet("/admin/reports", GetAdminReports).RequireAuthorization("admin");
    }

    private static IResult Login(AuthRequest request, AppDbContext db, TokenService tokens)
    {
        var user = FindUser(db, request.Username);
        if (user is null || !PasswordService.Verify(user, request.Password, out var needsRehash))
            return Results.Json(new ErrorDto { Message = "E-posta/telefon veya şifre hatalı." }, statusCode: 401);

        if (needsRehash)
        {
            user.Password = PasswordService.Hash(user, request.Password);
            db.SaveChanges();
        }

        return Results.Ok(new AuthResponse { Token = tokens.Create(user, request.Remember), User = ToUser(user) });
    }

    private static IResult Register(RegisterRequest request, AppDbContext db, TokenService tokens)
    {
        if (!TryNormalizeCustomer(request.FullName, request.Phone, request.Email, request.Password, true, out var n, out var error))
            return Results.Json(new ErrorDto { Message = error }, statusCode: 400);

        if (HasDuplicate(db, n.Email, n.Digits, null, out error))
            return Results.Json(new ErrorDto { Message = error }, statusCode: 400);

        var user = new UserEntity
        {
            FullName = n.FullName,
            Phone = n.Phone,
            Email = n.Email
        };
        user.Password = PasswordService.Hash(user, n.Password);
        db.Users.Add(user);
        db.SaveChanges();
        return Results.Ok(new AuthResponse { Token = tokens.Create(user, true), User = ToUser(user) });
    }

    private static IResult Me(ClaimsPrincipal principal, AppDbContext db)
    {
        var user = db.Users.AsNoTracking().FirstOrDefault(item => item.Id == UserId(principal));
        return user is null ? Results.Unauthorized() : Results.Ok(ToUser(user));
    }

    private static IResult UpdateProfile(ProfileRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        var user = db.Users.FirstOrDefault(item => item.Id == UserId(principal));
        if (user is null)
            return Results.Unauthorized();

        var fullName = request.FullName.Trim();
        var phone = request.Phone.Trim();
        if (fullName.Length == 0 || phone.Length == 0)
            return Results.Json(new ErrorDto { Message = "Ad ve telefon boş bırakılamaz." }, statusCode: 400);

        var digits = NormalizePhone(phone);
        if (digits.Length < 10)
            return Results.Json(new ErrorDto { Message = "Geçerli bir telefon numarası yazın." }, statusCode: 400);

        if (HasDuplicate(db, user.Email, digits, user.Id, out var error))
            return Results.Json(new ErrorDto { Message = error }, statusCode: 400);

        user.FullName = fullName;
        user.Phone = phone;
        db.SaveChanges();
        return Results.Ok(ToUser(user));
    }

    private static IResult ChangePassword(ChangePasswordRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        var user = db.Users.FirstOrDefault(item => item.Id == UserId(principal));
        if (user is null)
            return Results.Unauthorized();

        var current = request.CurrentPassword.Trim();
        var next = request.NewPassword.Trim();
        if (current.Length == 0 || next.Length == 0)
            return Results.Json(new ErrorDto { Message = "Mevcut ve yeni şifreyi yazın." }, statusCode: 400);

        if (!PasswordService.Verify(user, current, out _))
            return Results.Json(new ErrorDto { Message = "Mevcut şifreniz hatalı." }, statusCode: 400);

        if (next.Length < 6)
            return Results.Json(new ErrorDto { Message = "Yeni şifre en az 6 karakter olmalı." }, statusCode: 400);

        user.Password = PasswordService.Hash(user, next);
        db.SaveChanges();
        return Results.Ok();
    }

    private static IResult SelectAddress(int id, ClaimsPrincipal principal, AppDbContext db)
    {
        var user = db.Users.FirstOrDefault(item => item.Id == UserId(principal));
        if (user is null)
            return Results.Unauthorized();

        if (!db.Addresses.Any(item => item.Id == id && item.UserId == user.Id))
            return Results.NotFound();

        user.SelectedAddressId = id;
        db.SaveChanges();
        return Results.Ok();
    }

    private static IResult GetBanner(AppDbContext db)
    {
        var row = db.HomeBanners.AsNoTracking().FirstOrDefault(item => item.IsActive)
            ?? db.HomeBanners.AsNoTracking().FirstOrDefault();
        return Results.Ok(new BannerDto
        {
            Eyebrow = string.IsNullOrWhiteSpace(row?.Eyebrow) || row.Eyebrow == "Mahalle Market"
                ? "Sanal Market"
                : row.Eyebrow,
            Title = row?.Title ?? "Taze ürünler kapında",
            ImageUrl = row?.ImageUrl ?? string.Empty
        });
    }

    private static IResult GetCategories(AppDbContext db) =>
        Results.Ok(db.Categories.AsNoTracking().Where(item => item.IsActive)
            .OrderBy(item => item.SortOrder).ThenBy(item => item.Name)
            .ToList().Select(item => ToCategory(item, 0)).ToList());

    private static IResult GetAllCategories(AppDbContext db)
    {
        var counts = db.Products.AsNoTracking()
            .GroupBy(item => item.CategoryId)
            .Select(group => new { group.Key, Count = group.Count() })
            .ToList()
            .Where(item => item.Key is int)
            .ToDictionary(item => item.Key!.Value, item => item.Count);
        return Results.Ok(db.Categories.AsNoTracking()
            .OrderBy(item => item.SortOrder).ThenBy(item => item.Name)
            .ToList()
            .Select(item => ToCategory(item, counts.GetValueOrDefault(item.Id)))
            .ToList());
    }

    private static IResult SaveCategory(CategoryDto dto, AppDbContext db)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return Results.Json(new ErrorDto { Message = "Kategori adını yazın." }, statusCode: 400);

        var entity = dto.Id > 0 ? db.Categories.FirstOrDefault(item => item.Id == dto.Id) : null;
        var isNew = entity is null;
        entity ??= new CategoryEntity();
        entity.Name = dto.Name.Trim();
        if (!TryNormalizeImageUrl(dto.ImageUrl, out var categoryImage, out var categoryImageError))
            return Results.Json(new ErrorDto { Message = categoryImageError }, statusCode: 400);
        entity.ImageUrl = categoryImage;
        entity.IconKey = string.IsNullOrWhiteSpace(dto.IconKey) ? "category" : dto.IconKey;
        entity.IsActive = dto.IsActive;
        if (isNew)
        {
            entity.SortOrder = db.Categories.Any() ? db.Categories.Max(item => item.SortOrder) + 1 : 1;
            db.Categories.Add(entity);
        }
        db.SaveChanges();
        return Results.Ok(ToCategory(entity, db.Products.Count(item => item.CategoryId == entity.Id)));
    }

    private static IResult DeleteCategory(int id, AppDbContext db)
    {
        var entity = db.Categories.FirstOrDefault(item => item.Id == id);
        if (entity is not null)
        {
            db.Categories.Remove(entity);
            db.SaveChanges();
        }
        return Results.Ok();
    }

    private static IResult SetCategoryActive(int id, ActiveRequest request, AppDbContext db)
    {
        var entity = db.Categories.FirstOrDefault(item => item.Id == id);
        if (entity is null)
            return Results.NotFound();
        entity.IsActive = request.IsActive;
        db.SaveChanges();
        return Results.Ok();
    }

    private static IResult MoveCategory(int id, int direction, AppDbContext db)
    {
        if (direction is not 1 and not -1)
            return Results.BadRequest();
        var rows = db.Categories.OrderBy(item => item.SortOrder).ThenBy(item => item.Name).ToList();
        var index = rows.FindIndex(item => item.Id == id);
        var swap = index + direction;
        if (index < 0 || swap < 0 || swap >= rows.Count)
            return Results.Ok();
        (rows[index].SortOrder, rows[swap].SortOrder) = (rows[swap].SortOrder, rows[index].SortOrder);
        db.SaveChanges();
        return Results.Ok();
    }

    private static IResult GetShopProducts(AppDbContext db, ClaimsPrincipal principal, int? categoryId, string? q, bool campaigns = false, bool frequent = false)
    {
        CampaignOps.EnsureCurrent(db);
        var names = CategoryNames(db);
        if (frequent)
            return Results.Ok(GetFrequentProducts(db, principal, names));

        var query = db.Products.AsNoTracking().Where(item => item.IsActive && item.Stock > 0);
        if (campaigns)
            query = query.Where(item => item.IsCampaign);
        else if (categoryId is int id)
            query = query.Where(item => item.CategoryId == id);

        var items = query.ToList();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            items = items.Where(item =>
                item.Name.Contains(term, StringComparison.CurrentCultureIgnoreCase)
                || item.Unit.Contains(term, StringComparison.CurrentCultureIgnoreCase)
                || item.Sku.Contains(term, StringComparison.CurrentCultureIgnoreCase)).ToList();
        }

        return Results.Ok(items.Select(item => ToProduct(item, NameOf(names, item.CategoryId))).ToList());
    }

    private static IResult GetAllProducts(AppDbContext db)
    {
        var names = CategoryNames(db);
        return Results.Ok(db.Products.AsNoTracking().ToList()
            .OrderBy(item => item.Name)
            .Select(item => ToProduct(item, NameOf(names, item.CategoryId)))
            .ToList());
    }

    private static IResult GetProduct(string id, AppDbContext db)
    {
        var item = db.Products.AsNoTracking().FirstOrDefault(product => product.Id == id);
        return item is null
            ? Results.NotFound()
            : Results.Ok(ToProduct(item, NameOf(CategoryNames(db), item.CategoryId)));
    }

    private static IResult SaveProduct(ProductDto dto, AppDbContext db)
    {
        if (string.IsNullOrWhiteSpace(dto.Name) || dto.Price <= 0)
            return Results.Json(new ErrorDto { Message = "Ürün adı ve fiyat gerekli." }, statusCode: 400);

        var entity = db.Products.FirstOrDefault(item => item.Id == dto.Id);
        var isNew = entity is null;
        entity ??= new ProductEntity { Id = string.IsNullOrWhiteSpace(dto.Id) ? Guid.NewGuid().ToString("N")[..12] : dto.Id };
        entity.CategoryId = dto.CategoryId is > 0 ? dto.CategoryId : null;
        entity.Name = dto.Name.Trim();
        entity.Description = dto.Description.Trim();
        entity.Sku = string.IsNullOrWhiteSpace(dto.Sku) ? $"MM-{DateTime.Now:HHmmss}" : dto.Sku.Trim();
        entity.Unit = string.IsNullOrWhiteSpace(dto.Unit) ? "Adet" : dto.Unit.Trim();
        entity.Price = dto.Price;
        entity.OriginalPrice = dto.OriginalPrice is > 0 ? dto.OriginalPrice : null;
        if (!TryNormalizeImageUrl(dto.ImageUrl, out var productImage, out var productImageError))
            return Results.Json(new ErrorDto { Message = productImageError }, statusCode: 400);
        entity.ImageUrl = productImage;
        entity.Stock = Math.Max(0, dto.Stock);
        entity.ExcludeFromMinCart = dto.ExcludeFromMinCart;
        entity.IsActive = entity.Stock <= 0 ? false : dto.IsActive;
        entity.IsDiscountBadge = entity.OriginalPrice is { } original && original > entity.Price;
        entity.Badge = entity.IsDiscountBadge && entity.OriginalPrice is { } old && old > 0
            ? $"%{(int)Math.Round((1 - entity.Price / old) * 100)}"
            : null;
        if (isNew)
            db.Products.Add(entity);
        db.SaveChanges();
        return Results.Ok(ToProduct(entity, NameOf(CategoryNames(db), entity.CategoryId)));
    }

    private static IResult DeleteProduct(string id, AppDbContext db)
    {
        var entity = db.Products.FirstOrDefault(item => item.Id == id);
        if (entity is not null)
        {
            db.Products.Remove(entity);
            db.SaveChanges();
        }
        return Results.Ok();
    }

    private static IResult SetProductActive(string id, ActiveRequest request, AppDbContext db)
    {
        var entity = db.Products.FirstOrDefault(item => item.Id == id);
        if (entity is null)
            return Results.NotFound();
        if (request.IsActive && entity.Stock <= 0)
            return Results.Json(new ErrorDto { Message = "Stok 0 olan ürün açılamaz." }, statusCode: 400);
        entity.IsActive = request.IsActive;
        db.SaveChanges();
        return Results.Ok();
    }

    private static IResult SetProductStock(string id, StockUpdateRequest request, AppDbContext db)
    {
        var entity = db.Products.FirstOrDefault(item => item.Id == id);
        if (entity is null)
            return Results.NotFound();

        entity.Stock = Math.Max(0, request.Stock);
        entity.IsActive = entity.Stock > 0;
        db.SaveChanges();
        return Results.Ok(ToProduct(entity, NameOf(CategoryNames(db), entity.CategoryId)));
    }

    private static IResult GetSettings(AppDbContext db)
    {
        var row = db.StoreSettings.AsNoTracking().First(item => item.Id == 1);
        return Results.Ok(new SettingsDto
        {
            DeliveryFee = row.DeliveryFee,
            MinCartAmount = row.MinCartAmount,
            OpenMinutes = row.OpenMinutes,
            CloseMinutes = row.CloseMinutes
        });
    }

    private static IResult SaveSettings(SettingsDto dto, AppDbContext db)
    {
        if (dto.DeliveryFee < 0 || dto.MinCartAmount < 0)
            return Results.Json(new ErrorDto { Message = "Tutarlar negatif olamaz." }, statusCode: 400);
        var row = db.StoreSettings.First(item => item.Id == 1);
        row.DeliveryFee = decimal.Round(dto.DeliveryFee, 2);
        row.MinCartAmount = decimal.Round(dto.MinCartAmount, 2);
        row.OpenMinutes = Math.Clamp(dto.OpenMinutes, 0, 24 * 60 - 1);
        row.CloseMinutes = Math.Clamp(dto.CloseMinutes, 0, 24 * 60 - 1);
        db.SaveChanges();
        return GetSettings(db);
    }

    private static IResult ListAddresses(ClaimsPrincipal principal, AppDbContext db) =>
        Results.Ok(db.Addresses.AsNoTracking().Where(item => item.UserId == UserId(principal))
            .OrderByDescending(item => item.IsDefault).ThenBy(item => item.Id)
            .Select(item => new AddressDto { Id = item.Id, Title = item.Title, Detail = item.Detail, IsDefault = item.IsDefault })
            .ToList());

    private static IResult UpsertAddress(AddressRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        var userId = UserId(principal);
        AddressEntity entity;
        if (request.Id is int existingId)
        {
            entity = db.Addresses.First(item => item.Id == existingId && item.UserId == userId);
        }
        else
        {
            entity = new AddressEntity { UserId = userId };
            db.Addresses.Add(entity);
        }

        entity.Title = request.Title.Trim();
        entity.Detail = request.Detail.Trim();
        var otherCount = db.Addresses.Count(item => item.UserId == userId && item.Id != entity.Id);
        if (request.IsDefault || otherCount == 0)
        {
            foreach (var item in db.Addresses.Where(item => item.UserId == userId))
                item.IsDefault = false;
            entity.IsDefault = true;
        }

        db.SaveChanges();
        var user = db.Users.First(item => item.Id == userId);
        if (entity.IsDefault)
            user.SelectedAddressId = entity.Id;
        db.SaveChanges();
        return Results.Ok(new AddressDto { Id = entity.Id, Title = entity.Title, Detail = entity.Detail, IsDefault = entity.IsDefault });
    }

    private static IResult DeleteAddress(int id, ClaimsPrincipal principal, AppDbContext db)
    {
        var userId = UserId(principal);
        var entity = db.Addresses.FirstOrDefault(item => item.Id == id && item.UserId == userId);
        if (entity is null)
            return Results.Ok();
        db.Addresses.Remove(entity);
        db.SaveChanges();
        if (!db.Addresses.Any(item => item.UserId == userId && item.IsDefault))
        {
            var first = db.Addresses.FirstOrDefault(item => item.UserId == userId);
            if (first is not null)
            {
                first.IsDefault = true;
                db.SaveChanges();
            }
        }
        return Results.Ok();
    }

    private static IResult SetDefaultAddress(int id, ClaimsPrincipal principal, AppDbContext db)
    {
        var userId = UserId(principal);
        foreach (var item in db.Addresses.Where(item => item.UserId == userId))
            item.IsDefault = item.Id == id;
        db.SaveChanges();
        return Results.Ok();
    }

    private static IResult GetCart(ClaimsPrincipal principal, AppDbContext db)
    {
        var names = CategoryNames(db);
        var lines = db.CartLines.AsNoTracking().Where(item => item.UserId == UserId(principal)).ToList();
        var ids = lines.Select(item => item.ProductId).Distinct().ToList();
        var products = db.Products.AsNoTracking().Where(item => ids.Contains(item.Id)).ToDictionary(item => item.Id);

        return Results.Ok(new CartDto
        {
            Items = lines.Select(item => new CartItemDto
            {
                ProductId = item.ProductId,
                Quantity = item.Quantity,
                Product = products.TryGetValue(item.ProductId, out var product)
                    ? ToProduct(product, NameOf(names, product.CategoryId))
                    : null
            }).ToList()
        });
    }

    private static IResult SaveCart(CartDto dto, ClaimsPrincipal principal, AppDbContext db)
    {
        var userId = UserId(principal);
        db.CartLines.RemoveRange(db.CartLines.Where(item => item.UserId == userId));
        foreach (var item in dto.Items.Where(item => item.Quantity > 0))
        {
            db.CartLines.Add(new CartLineEntity
            {
                UserId = userId,
                ProductId = item.ProductId,
                Quantity = item.Quantity
            });
        }
        db.SaveChanges();
        return Results.Ok();
    }

    private static IResult MyOrders(ClaimsPrincipal principal, AppDbContext db) =>
        Results.Ok(LoadOrders(db, item => item.UserId == UserId(principal)));

    private static IResult AllOrders(AppDbContext db) =>
        Results.Ok(LoadOrders(db, _ => true));

    private static IResult CourierOrders(ClaimsPrincipal principal, AppDbContext db)
    {
        var id = UserId(principal);
        return Results.Ok(LoadOrders(db, item => item.CourierId == id));
    }

    private static IResult PlaceOrder(PlaceOrderRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        var user = db.Users.FirstOrDefault(item => item.Id == UserId(principal));
        if (user is null)
            return Results.Unauthorized();

        var settings = db.StoreSettings.AsNoTracking().First(item => item.Id == 1);
        if (!IsOpen(settings))
            return Results.Json(new ErrorDto { Message = "Şu an sipariş alınmıyor." }, statusCode: 400);

        if (request.Lines.Count == 0)
            return Results.Json(new ErrorDto { Message = "Sepet boş." }, statusCode: 400);

        var lines = new List<OrderLineEntity>();
        decimal subtotal = 0;
        decimal eligible = 0;
        foreach (var line in request.Lines)
        {
            var product = db.Products.FirstOrDefault(item => item.Id == line.ProductId);
            if (product is null || product.Stock < line.Quantity || !product.IsActive)
                return Results.Json(new ErrorDto { Message = "Sepetteki bir ürün tükendi veya yetersiz stokta." }, statusCode: 400);

            var amount = product.Price * line.Quantity;
            subtotal += amount;
            if (!product.ExcludeFromMinCart)
                eligible += amount;
            lines.Add(new OrderLineEntity
            {
                ProductId = product.Id,
                Name = product.Name,
                Quantity = line.Quantity,
                Price = product.Price,
                ImageUrl = product.ImageUrl
            });
        }

        if (settings.MinCartAmount > 0 && eligible < settings.MinCartAmount)
            return Results.Json(new ErrorDto { Message = $"Minimum sepet tutarı ₺{settings.MinCartAmount:0.00}." }, statusCode: 400);

        var delivery = settings.DeliveryFee;
        decimal discount = 0;
        if (!string.IsNullOrWhiteSpace(request.CouponCode))
        {
            var coupon = CampaignOps.FindActiveCoupon(db, request.CouponCode);
            if (coupon is null)
                return Results.Json(new ErrorDto { Message = "Kupon kodu geçersiz veya süresi dolmuş." }, statusCode: 400);

            discount = Math.Min(subtotal, decimal.Round(subtotal * coupon.Percent / 100m, 2));
        }

        var createdAt = DateTime.Now;
        var entity = new OrderEntity
        {
            UserId = user.Id,
            Number = GenerateOrderNumber(createdAt),
            CreatedAt = createdAt,
            Summary = $"{lines.Sum(item => item.Quantity)} ürün • Siparişiniz alındı.",
            Note = request.Note.Trim(),
            PaymentMethod = (PaymentMethod)request.PaymentMethod,
            AddressTitle = request.AddressTitle.Trim(),
            AddressDetail = request.AddressDetail.Trim(),
            Subtotal = subtotal,
            DeliveryFee = delivery,
            Discount = discount,
            Total = Math.Max(0, subtotal + delivery - discount),
            Progress = 0.1,
            Status = OrderStatus.New,
            Lines = lines
        };

        using var tx = db.Database.BeginTransaction();
        if (!StockOps.TryHold(db, entity.Lines, out var error))
        {
            tx.Rollback();
            return Results.Json(new ErrorDto { Message = error }, statusCode: 400);
        }

        entity.StockHeld = true;
        db.Orders.Add(entity);
        db.CartLines.RemoveRange(db.CartLines.Where(item => item.UserId == user.Id));
        NotificationOps.AddOrderReceived(db, entity);
        db.SaveChanges();
        tx.Commit();
        return Results.Ok(ToOrder(entity, user));
    }

    private static IResult CancelOrder(string number, StatusRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        var userId = UserId(principal);
        var entity = db.Orders.Include(item => item.Lines)
            .FirstOrDefault(item => item.Number == number && item.UserId == userId);
        if (entity is null || entity.Status is not (OrderStatus.New or OrderStatus.Preparing))
            return Results.Json(new ErrorDto { Message = "Bu sipariş iptal edilemez." }, statusCode: 400);

        StockOps.Release(db, entity);
        RestoreCart(db, entity);
        entity.Summary = "Sipariş iptal edildi.";
        entity.CancelReason = request.Reason?.Trim() ?? string.Empty;
        entity.Progress = 0;
        entity.Status = OrderStatus.Cancelled;
        NotificationOps.AddOrderCancelled(db, entity);
        db.SaveChanges();
        var user = db.Users.AsNoTracking().FirstOrDefault(item => item.Id == entity.UserId);
        return Results.Ok(ToOrder(entity, user));
    }

    private static IResult AdminStatus(string number, StatusRequest request, AppDbContext db)
    {
        var entity = db.Orders.Include(item => item.Lines).FirstOrDefault(item => item.Number == number);
        if (entity is null)
            return Results.NotFound();

        var status = (OrderStatus)request.Status;
        if (!CanAdminChange(entity.Status, status) || status is OrderStatus.OnTheWay)
            return Results.Json(new ErrorDto { Message = "Bu sipariş için bu işlem yapılamaz." }, statusCode: 400);

        if (status is OrderStatus.Cancelled or OrderStatus.DeliveryFailed)
            StockOps.Release(db, entity);
        if (status is OrderStatus.Cancelled)
            RestoreCart(db, entity);
        else if (status is OrderStatus.Delivered && !StockOps.TryEnsureHeld(db, entity, out var holdError))
            return Results.Json(new ErrorDto { Message = holdError }, statusCode: 400);

        var quantity = entity.Lines.Sum(item => item.Quantity);
        entity.Status = status;
        entity.Summary = status switch
        {
            OrderStatus.Preparing => $"{quantity} ürün • Siparişiniz toplanıyor.",
            OrderStatus.Delivered => "Sipariş teslim edildi.",
            OrderStatus.DeliveryFailed => "Teslimat tamamlanamadı.",
            OrderStatus.Cancelled => "Sipariş iptal edildi.",
            _ => entity.Summary
        };
        entity.Progress = status switch
        {
            OrderStatus.Preparing => 0.25,
            OrderStatus.Delivered => 1,
            OrderStatus.DeliveryFailed => 0.5,
            OrderStatus.Cancelled => 0,
            _ => entity.Progress
        };
        if (status is OrderStatus.Cancelled)
            entity.CancelReason = request.Reason?.Trim() ?? string.Empty;
        if (status is OrderStatus.DeliveryFailed)
            entity.FailReason = request.Reason?.Trim() ?? string.Empty;

        switch (status)
        {
            case OrderStatus.Preparing:
                NotificationOps.AddOrderPreparing(db, entity);
                break;
            case OrderStatus.Delivered:
                NotificationOps.AddOrderDelivered(db, entity);
                break;
            case OrderStatus.DeliveryFailed:
                NotificationOps.AddOrderDeliveryFailed(db, entity);
                break;
            case OrderStatus.Cancelled:
                NotificationOps.AddOrderCancelled(db, entity);
                break;
        }

        db.SaveChanges();
        var user = db.Users.AsNoTracking().FirstOrDefault(item => item.Id == entity.UserId);
        return Results.Ok(ToOrder(entity, user));
    }

    private static IResult Dispatch(string number, DispatchRequest request, AppDbContext db)
    {
        var entity = db.Orders.Include(item => item.Lines).FirstOrDefault(item => item.Number == number);
        var courier = db.Users.FirstOrDefault(item => item.Id == request.CourierId && item.IsCourier);
        if (entity is null || courier is null || !CanAdminChange(entity.Status, OrderStatus.OnTheWay))
            return Results.Json(new ErrorDto { Message = "Bu sipariş kuryeye verilemez." }, statusCode: 400);

        if (!StockOps.TryEnsureHeld(db, entity, out var error))
            return Results.Json(new ErrorDto { Message = error }, statusCode: 400);

        var quantity = entity.Lines.Sum(item => item.Quantity);
        entity.CourierId = courier.Id;
        entity.CourierName = courier.FullName;
        entity.FailReason = string.Empty;
        entity.CancelReason = string.Empty;
        entity.Summary = $"{quantity} ürün • Kurye ({courier.FullName}) yolda.";
        entity.Progress = 0.75;
        entity.Status = OrderStatus.OnTheWay;
        NotificationOps.AddOrderOnTheWay(db, entity);
        db.SaveChanges();
        var user = db.Users.AsNoTracking().FirstOrDefault(item => item.Id == entity.UserId);
        return Results.Ok(ToOrder(entity, user));
    }

    private static IResult MarkDelivered(string number, ClaimsPrincipal principal, AppDbContext db)
    {
        var entity = db.Orders.Include(item => item.Lines).FirstOrDefault(item => item.Number == number);
        if (entity is null || entity.Status is not OrderStatus.OnTheWay)
            return Results.Json(new ErrorDto { Message = "Bu sipariş teslim edilemez." }, statusCode: 400);

        var isCourier = principal.IsInRole("courier") && entity.CourierId == UserId(principal);
        var isAdmin = principal.IsInRole("admin");
        if (!isCourier && !isAdmin)
            return Results.Forbid();

        if (!StockOps.TryEnsureHeld(db, entity, out var error))
            return Results.Json(new ErrorDto { Message = error }, statusCode: 400);

        entity.Summary = "Sipariş teslim edildi.";
        entity.Progress = 1;
        entity.FailReason = string.Empty;
        entity.Status = OrderStatus.Delivered;
        NotificationOps.AddOrderDelivered(db, entity);
        db.SaveChanges();
        var user = db.Users.AsNoTracking().FirstOrDefault(item => item.Id == entity.UserId);
        return Results.Ok(ToOrder(entity, user));
    }

    private static IResult MarkFailed(string number, StatusRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        var courierId = UserId(principal);
        var entity = db.Orders.Include(item => item.Lines)
            .FirstOrDefault(item => item.Number == number && item.CourierId == courierId);
        if (entity is null || entity.Status is not OrderStatus.OnTheWay)
            return Results.Json(new ErrorDto { Message = "Bu sipariş güncellenemez." }, statusCode: 400);

        StockOps.Release(db, entity);
        entity.Summary = "Teslimat tamamlanamadı.";
        entity.FailReason = request.Reason?.Trim() ?? string.Empty;
        entity.Progress = 0.5;
        entity.Status = OrderStatus.DeliveryFailed;
        NotificationOps.AddOrderDeliveryFailed(db, entity);
        db.SaveChanges();
        var user = db.Users.AsNoTracking().FirstOrDefault(item => item.Id == entity.UserId);
        return Results.Ok(ToOrder(entity, user));
    }

    private static IResult ListCouriers(AppDbContext db) =>
        Results.Ok(db.Users.AsNoTracking().Where(item => item.IsCourier).OrderBy(item => item.FullName)
            .Select(item => new CourierDto { Id = item.Id, FullName = item.FullName, Phone = item.Phone, Email = item.Email })
            .ToList());

    private static IResult CreateCourier(CourierRequest request, AppDbContext db)
    {
        if (!TryNormalizeCustomer(request.FullName, request.Phone, request.Email, request.Password, true, out var n, out var error))
            return Results.Json(new ErrorDto { Message = error }, statusCode: 400);
        if (HasDuplicate(db, n.Email, n.Digits, null, out error))
            return Results.Json(new ErrorDto { Message = error }, statusCode: 400);
        var courier = new UserEntity
        {
            FullName = n.FullName,
            Phone = n.Phone,
            Email = n.Email,
            IsCourier = true
        };
        courier.Password = PasswordService.Hash(courier, n.Password);
        db.Users.Add(courier);
        db.SaveChanges();
        return Results.Ok();
    }

    private static IResult UpdateCourier(int id, CourierRequest request, AppDbContext db)
    {
        if (!TryNormalizeCustomer(request.FullName, request.Phone, request.Email, request.Password, false, out var n, out var error))
            return Results.Json(new ErrorDto { Message = error }, statusCode: 400);
        var user = db.Users.FirstOrDefault(item => item.Id == id && item.IsCourier);
        if (user is null)
            return Results.NotFound();
        if (HasDuplicate(db, n.Email, n.Digits, id, out error))
            return Results.Json(new ErrorDto { Message = error }, statusCode: 400);
        user.FullName = n.FullName;
        user.Phone = n.Phone;
        user.Email = n.Email;
        if (n.Password.Length > 0)
            user.Password = PasswordService.Hash(user, n.Password);
        foreach (var order in db.Orders.Include(item => item.Lines).Where(item => item.CourierId == id))
        {
            order.CourierName = n.FullName;
            if (order.Status is OrderStatus.OnTheWay)
                order.Summary = $"{order.Lines.Sum(line => line.Quantity)} ürün • Kurye ({n.FullName}) yolda.";
        }
        db.SaveChanges();
        return Results.Ok();
    }

    private static IResult DeleteCourier(int id, AppDbContext db)
    {
        var user = db.Users.FirstOrDefault(item => item.Id == id && item.IsCourier);
        if (user is null)
            return Results.NotFound();
        if (db.Orders.Any(item => item.CourierId == id && item.Status == OrderStatus.OnTheWay))
            return Results.Json(new ErrorDto { Message = "Bu kuryenin yolda siparişi var." }, statusCode: 400);
        db.Users.Remove(user);
        db.SaveChanges();
        return Results.Ok();
    }

    private static IResult ListFavorites(ClaimsPrincipal principal, AppDbContext db)
    {
        var userId = UserId(principal);
        var productIds = db.Favorites
            .AsNoTracking()
            .Where(item => item.UserId == userId)
            .OrderByDescending(item => item.Id)
            .Select(item => item.ProductId)
            .ToList();

        if (productIds.Count == 0)
            return Results.Ok(new List<ProductDto>());

        var names = CategoryNames(db);
        var products = db.Products
            .AsNoTracking()
            .Where(item => productIds.Contains(item.Id))
            .ToDictionary(item => item.Id);

        var ordered = productIds
            .Where(products.ContainsKey)
            .Select(id => ToProduct(products[id], NameOf(names, products[id].CategoryId)))
            .ToList();

        return Results.Ok(ordered);
    }

    private static IResult AddFavorite(string productId, ClaimsPrincipal principal, AppDbContext db)
    {
        var userId = UserId(principal);
        if (string.IsNullOrWhiteSpace(productId) || !db.Products.Any(item => item.Id == productId))
            return Results.NotFound();

        if (!db.Favorites.Any(item => item.UserId == userId && item.ProductId == productId))
        {
            db.Favorites.Add(new FavoriteEntity { UserId = userId, ProductId = productId });
            db.SaveChanges();
        }

        return Results.Ok();
    }

    private static IResult RemoveFavorite(string productId, ClaimsPrincipal principal, AppDbContext db)
    {
        var userId = UserId(principal);
        var rows = db.Favorites.Where(item => item.UserId == userId && item.ProductId == productId);
        db.Favorites.RemoveRange(rows);
        db.SaveChanges();
        return Results.Ok();
    }

    private static IResult ListNotifications(ClaimsPrincipal principal, AppDbContext db)
    {
        var userId = UserId(principal);
        var rows = db.Notifications
            .AsNoTracking()
            .Where(item => item.UserId == userId)
            .OrderByDescending(item => item.Id)
            .Take(100)
            .Select(item => new NotificationDto
            {
                Id = item.Id,
                Kind = (int)item.Kind,
                Title = item.Title,
                Message = item.Message,
                TimeText = item.TimeText,
                OrderNumber = item.OrderNumber,
                IsRead = item.IsRead
            })
            .ToList();

        return Results.Ok(rows);
    }

    private static IResult MarkAllNotificationsRead(ClaimsPrincipal principal, AppDbContext db)
    {
        var userId = UserId(principal);
        foreach (var row in db.Notifications.Where(item => item.UserId == userId && !item.IsRead))
            row.IsRead = true;
        db.SaveChanges();
        return Results.Ok();
    }

    private static IResult NotifyCustomersBroadcast(BroadcastRequest request, AppDbContext db)
    {
        var count = NotificationOps.NotifyCustomers(db, request.Title, request.Message);
        return Results.Ok(new BroadcastNotifyResponse { Count = count });
    }

    private static IResult ListCampaigns(AppDbContext db)
    {
        CampaignOps.EnsureCurrent(db);
        var rows = db.DiscountCampaigns
            .AsNoTracking()
            .Include(item => item.Targets)
            .OrderByDescending(item => item.Id)
            .ToList()
            .Select(ToCampaign)
            .ToList();
        return Results.Ok(rows);
    }

    private static IResult SaveCampaign(DiscountCampaignDto dto, AppDbContext db)
    {
        var title = dto.Title.Trim();
        if (title.Length == 0)
            return Results.Json(new ErrorDto { Message = "Kampanya başlığını yazın." }, statusCode: 400);

        if (dto.Percent is < 1 or > 90)
            return Results.Json(new ErrorDto { Message = "İndirim oranı 1 ile 90 arasında olmalı." }, statusCode: 400);

        if (dto.Scope == CampaignOps.ScopeCategories && dto.CategoryIds.Count == 0)
            return Results.Json(new ErrorDto { Message = "En az bir kategori seçin." }, statusCode: 400);

        if (dto.Scope == CampaignOps.ScopeProducts && dto.ProductIds.Count == 0)
            return Results.Json(new ErrorDto { Message = "En az bir ürün seçin." }, statusCode: 400);

        var couponCode = string.Empty;
        if (dto.Scope == CampaignOps.ScopeCoupon)
        {
            couponCode = CampaignOps.NormalizeCoupon(dto.CouponCode);
            if (couponCode.Length < 4)
                return Results.Json(new ErrorDto { Message = "Kupon kodu en az 4 karakter olmalı." }, statusCode: 400);

            var taken = db.DiscountCampaigns.Any(item =>
                item.Id != dto.Id
                && item.Scope == CampaignOps.ScopeCoupon
                && item.CouponCode == couponCode);
            if (taken)
                return Results.Json(new ErrorDto { Message = "Bu kupon kodu zaten kullanılıyor." }, statusCode: 400);
        }

        if (dto.EndAt is DateTime end && end.Date < dto.StartAt.Date)
            return Results.Json(new ErrorDto { Message = "Bitiş tarihi başlangıçtan önce olamaz." }, statusCode: 400);

        var entity = dto.Id > 0
            ? db.DiscountCampaigns
                .Include(item => item.Targets)
                .Include(item => item.Snapshots)
                .FirstOrDefault(item => item.Id == dto.Id)
            : null;
        var isNew = entity is null;
        entity ??= new DiscountCampaignEntity();

        if (entity.IsApplied)
            CampaignOps.Revert(db, entity);

        entity.Title = title;
        entity.Percent = decimal.Round(dto.Percent, 0);
        entity.Scope = dto.Scope;
        entity.StartAt = dto.StartAt.Date;
        entity.EndAt = dto.EndAt?.Date.AddDays(1).AddTicks(-1);
        entity.IsActive = dto.IsActive;
        entity.CouponCode = couponCode;

        entity.Targets.Clear();
        if (dto.Scope == CampaignOps.ScopeCategories)
        {
            foreach (var id in dto.CategoryIds.Distinct())
                entity.Targets.Add(new DiscountCampaignTargetEntity { CategoryId = id });
        }
        else if (dto.Scope == CampaignOps.ScopeProducts)
        {
            foreach (var id in dto.ProductIds.Distinct())
                entity.Targets.Add(new DiscountCampaignTargetEntity { ProductId = id });
        }

        if (isNew)
            db.DiscountCampaigns.Add(entity);

        db.SaveChanges();

        if (CampaignOps.ShouldApply(entity) && entity.Scope != CampaignOps.ScopeCoupon)
        {
            db.Entry(entity).Collection(item => item.Targets).Load();
            CampaignOps.Apply(db, entity);
            db.SaveChanges();
        }

        return Results.Ok(ToCampaign(entity));
    }

    private static IResult DeleteCampaign(int id, AppDbContext db)
    {
        var entity = db.DiscountCampaigns
            .Include(item => item.Targets)
            .Include(item => item.Snapshots)
            .FirstOrDefault(item => item.Id == id);
        if (entity is null)
            return Results.Ok();

        if (entity.IsApplied)
            CampaignOps.Revert(db, entity);

        db.DiscountCampaigns.Remove(entity);
        db.SaveChanges();
        return Results.Ok();
    }

    private static IResult ValidateCoupon(string code, AppDbContext db)
    {
        var coupon = CampaignOps.FindActiveCoupon(db, code);
        return coupon is null
            ? Results.NotFound(new ErrorDto { Message = "Kupon kodu geçersiz veya süresi dolmuş." })
            : Results.Ok(ToCampaign(coupon));
    }

    private static IResult ListBanners(AppDbContext db) =>
        Results.Ok(db.HomeBanners
            .AsNoTracking()
            .OrderByDescending(item => item.IsActive)
            .ThenByDescending(item => item.Id)
            .Select(item => new HomeBannerDto
            {
                Id = item.Id,
                Eyebrow = item.Eyebrow,
                Title = item.Title,
                ImageUrl = item.ImageUrl,
                IsActive = item.IsActive
            })
            .ToList());

    private static IResult SaveBanner(HomeBannerDto dto, AppDbContext db)
    {
        var title = dto.Title.Trim();
        var eyebrow = dto.Eyebrow.Trim();
        if (title.Length == 0 || eyebrow.Length == 0)
            return Results.Json(new ErrorDto { Message = "Üst yazı ve başlığı yazın." }, statusCode: 400);

        var entity = dto.Id > 0 ? db.HomeBanners.FirstOrDefault(item => item.Id == dto.Id) : null;
        var isNew = entity is null;
        entity ??= new HomeBannerEntity();
        entity.Eyebrow = eyebrow;
        entity.Title = title;
        if (!TryNormalizeImageUrl(dto.ImageUrl, out var bannerImage, out var bannerImageError))
            return Results.Json(new ErrorDto { Message = bannerImageError }, statusCode: 400);
        entity.ImageUrl = bannerImage;
        entity.IsActive = dto.IsActive;

        if (isNew)
            db.HomeBanners.Add(entity);

        db.SaveChanges();

        if (entity.IsActive)
        {
            foreach (var banner in db.HomeBanners)
                banner.IsActive = banner.Id == entity.Id;
            db.SaveChanges();
        }

        return Results.Ok(new HomeBannerDto
        {
            Id = entity.Id,
            Eyebrow = entity.Eyebrow,
            Title = entity.Title,
            ImageUrl = entity.ImageUrl,
            IsActive = entity.IsActive
        });
    }

    private static IResult DeleteBanner(int id, AppDbContext db)
    {
        var entity = db.HomeBanners.FirstOrDefault(item => item.Id == id);
        if (entity is not null)
        {
            db.HomeBanners.Remove(entity);
            db.SaveChanges();
        }
        return Results.Ok();
    }

    private static IResult ActivateBanner(int id, AppDbContext db)
    {
        foreach (var banner in db.HomeBanners)
            banner.IsActive = banner.Id == id;
        db.SaveChanges();
        return Results.Ok();
    }

    private static IResult ListBroadcasts(AppDbContext db) =>
        Results.Ok(db.Broadcasts
            .AsNoTracking()
            .OrderByDescending(item => item.Id)
            .Select(item => new BroadcastDto
            {
                Id = item.Id,
                Title = item.Title,
                Message = item.Message,
                SentAt = item.SentAt
            })
            .ToList());

    private static IResult CreateBroadcast(BroadcastRequest request, AppDbContext db)
    {
        var title = request.Title.Trim();
        var message = request.Message.Trim();
        if (title.Length == 0 || message.Length == 0)
            return Results.Json(new ErrorDto { Message = "Başlık ve metni yazın." }, statusCode: 400);

        var entity = new BroadcastEntity
        {
            Title = title,
            Message = message,
            SentAt = DateTime.Now
        };
        db.Broadcasts.Add(entity);
        db.SaveChanges();
        return Results.Ok(new BroadcastDto
        {
            Id = entity.Id,
            Title = entity.Title,
            Message = entity.Message,
            SentAt = entity.SentAt
        });
    }

    private static async Task<IResult> UploadImage(HttpRequest httpRequest, IWebHostEnvironment env)
    {
        if (!httpRequest.HasFormContentType)
            return Results.Json(new ErrorDto { Message = "Görsel dosyası gerekli." }, statusCode: 400);

        var form = await httpRequest.ReadFormAsync();
        var file = form.Files.GetFile("file") ?? form.Files.FirstOrDefault();
        if (file is null || file.Length == 0)
            return Results.Json(new ErrorDto { Message = "Boş dosya yüklenemez." }, statusCode: 400);

        if (file.Length > 5 * 1024 * 1024)
            return Results.Json(new ErrorDto { Message = "Görsel en fazla 5 MB olabilir." }, statusCode: 400);

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext is not (".jpg" or ".jpeg" or ".png" or ".webp"))
            return Results.Json(new ErrorDto { Message = "Yalnızca JPG, PNG veya WEBP görselleri desteklenir." }, statusCode: 400);

        var folder = Path.Combine(env.ContentRootPath, "wwwroot", "uploads");
        Directory.CreateDirectory(folder);
        var fileName = $"{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(folder, fileName);

        await using (var stream = File.Create(fullPath))
            await file.CopyToAsync(stream);

        var url = $"/uploads/{fileName}";
        return Results.Ok(new UploadResponse { Url = url });
    }

    private static bool TryNormalizeImageUrl(string? url, out string normalized, out string error)
    {
        normalized = (url ?? string.Empty).Trim();
        error = string.Empty;
        if (normalized.Length == 0)
            return true;

        if (normalized.Contains(":\\", StringComparison.Ordinal)
            || normalized.StartsWith("\\\\", StringComparison.Ordinal)
            || normalized.Contains("/com.companyname.shoppingmaui/", StringComparison.OrdinalIgnoreCase)
            || normalized.Contains("\\com.companyname.shoppingmaui\\", StringComparison.OrdinalIgnoreCase))
        {
            error = "Görsel telefonda görünsün diye sunucuya yüklenmeli veya http(s) linki olmalı.";
            return false;
        }

        if (Uri.TryCreate(normalized, UriKind.Absolute, out var uri)
            && uri.AbsolutePath.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
        {
            normalized = uri.AbsolutePath;
        }

        return true;
    }

    private static IResult GetAdminDashboard(AppDbContext db)
    {
        var today = DateTime.Today;
        var orders = db.Orders.AsNoTracking().Include(item => item.Lines).OrderByDescending(item => item.CreatedAt).ToList();
        var nonCancelled = orders.Where(item => item.Status is not OrderStatus.Cancelled and not OrderStatus.DeliveryFailed).ToList();
        var todayOrders = orders.Where(item => item.CreatedAt >= today).ToList();
        var todayRevenue = todayOrders
            .Where(item => item.Status is not OrderStatus.Cancelled and not OrderStatus.DeliveryFailed)
            .Sum(item => item.Total);

        var products = db.Products.AsNoTracking().ToList();
        var names = CategoryNames(db);
        var lowStock = products
            .Where(item => item.Stock <= 5)
            .OrderBy(item => item.Stock)
            .ThenBy(item => item.Name)
            .Take(10)
            .Select(item => ToProduct(item, NameOf(names, item.CategoryId)))
            .ToList();

        var recent = orders.Take(5).ToList();
        var recentUserIds = recent.Select(item => item.UserId).Distinct().ToList();
        var users = db.Users.AsNoTracking().Where(item => recentUserIds.Contains(item.Id)).ToDictionary(item => item.Id);

        return Results.Ok(new AdminDashboardDto
        {
            TodayRevenue = todayRevenue,
            TotalRevenue = nonCancelled.Sum(item => item.Total),
            TodayOrderCount = todayOrders.Count,
            ActiveOrderCount = orders.Count(item => item.Status is OrderStatus.New or OrderStatus.Preparing or OrderStatus.OnTheWay),
            DeliveredOrderCount = orders.Count(item => item.Status is OrderStatus.Delivered),
            CancelledOrderCount = orders.Count(item => item.Status is OrderStatus.Cancelled or OrderStatus.DeliveryFailed),
            CustomerCount = db.Users.Count(item => !item.IsAdmin && !item.IsCourier),
            LowStockCount = products.Count(item => item.Stock is > 0 and <= 5),
            OutOfStockCount = products.Count(item => item.Stock <= 0),
            ActiveProductCount = products.Count(item => item.IsActive && item.Stock > 0),
            RecentOrders = recent.Select(item => ToOrder(item, users.GetValueOrDefault(item.UserId))).ToList(),
            LowStockProducts = lowStock
        });
    }

    private static IResult GetAdminCustomers(AppDbContext db)
    {
        var customers = db.Users
            .AsNoTracking()
            .Where(item => !item.IsAdmin && !item.IsCourier)
            .OrderBy(item => item.FullName)
            .ToList();

        var stats = db.Orders
            .AsNoTracking()
            .GroupBy(item => item.UserId)
            .Select(group => new
            {
                UserId = group.Key,
                OrderCount = group.Count(),
                TotalSpent = group
                    .Where(order => order.Status != OrderStatus.Cancelled && order.Status != OrderStatus.DeliveryFailed)
                    .Sum(order => order.Total),
                LastOrderAt = group.Max(order => (DateTime?)order.CreatedAt)
            })
            .ToDictionary(item => item.UserId);

        return Results.Ok(customers.Select(user =>
        {
            stats.TryGetValue(user.Id, out var stat);
            return new AdminCustomerDto
            {
                Id = user.Id,
                FullName = user.FullName,
                Phone = user.Phone,
                Email = user.Email,
                OrderCount = stat?.OrderCount ?? 0,
                TotalSpent = stat?.TotalSpent ?? 0m,
                LastOrderAt = stat?.LastOrderAt
            };
        }).ToList());
    }

    private static IResult GetAdminReports(AppDbContext db, int days = 30)
    {
        days = Math.Clamp(days, 1, 365);
        var since = DateTime.Today.AddDays(-(days - 1));
        var orders = db.Orders
            .AsNoTracking()
            .Include(item => item.Lines)
            .Where(item => item.CreatedAt >= since)
            .ToList();

        var validOrders = orders
            .Where(item => item.Status is not OrderStatus.Cancelled and not OrderStatus.DeliveryFailed)
            .ToList();
        var revenue = validOrders.Sum(item => item.Total);

        var topProducts = validOrders
            .SelectMany(item => item.Lines)
            .GroupBy(line => line.Name)
            .Select(group => new TopProductDto
            {
                Name = group.Key,
                Quantity = group.Sum(line => line.Quantity),
                Revenue = group.Sum(line => line.Price * line.Quantity)
            })
            .OrderByDescending(item => item.Quantity)
            .ThenByDescending(item => item.Revenue)
            .Take(10)
            .ToList();

        return Results.Ok(new AdminReportDto
        {
            Days = days,
            Revenue = revenue,
            OrderCount = orders.Count,
            DeliveredCount = orders.Count(item => item.Status is OrderStatus.Delivered),
            CancelledCount = orders.Count(item => item.Status is OrderStatus.Cancelled),
            FailedCount = orders.Count(item => item.Status is OrderStatus.DeliveryFailed),
            AverageOrderValue = validOrders.Count == 0 ? 0 : decimal.Round(revenue / validOrders.Count, 2),
            TopProducts = topProducts
        });
    }

    private static DiscountCampaignDto ToCampaign(DiscountCampaignEntity entity) => new()
    {
        Id = entity.Id,
        Title = entity.Title,
        Percent = entity.Percent,
        Scope = entity.Scope,
        StartAt = entity.StartAt,
        EndAt = entity.EndAt,
        IsActive = entity.IsActive,
        IsApplied = entity.IsApplied,
        CouponCode = entity.CouponCode,
        CategoryIds = entity.Targets.Where(item => item.CategoryId is int).Select(item => item.CategoryId!.Value).ToList(),
        ProductIds = entity.Targets.Where(item => !string.IsNullOrWhiteSpace(item.ProductId)).Select(item => item.ProductId!).ToList()
    };

    private static string GenerateOrderNumber(DateTime createdAt) =>
        $"MM-{createdAt:ddHHmmss}-{Random.Shared.Next(1000, 9999)}";

    public class ActiveRequest
    {
        public bool IsActive { get; set; }
    }

    private static List<OrderDto> LoadOrders(AppDbContext db, Expression<Func<OrderEntity, bool>> match)
    {
        var orders = db.Orders
            .AsNoTracking()
            .Include(item => item.Lines)
            .Where(match)
            .OrderByDescending(item => item.CreatedAt)
            .ToList();

        if (orders.Count == 0)
            return [];

        var userIds = orders.Select(item => item.UserId).Distinct().ToList();
        var users = db.Users
            .AsNoTracking()
            .Where(item => userIds.Contains(item.Id))
            .ToDictionary(item => item.Id);

        return orders
            .Select(item => ToOrder(item, users.GetValueOrDefault(item.UserId)))
            .ToList();
    }

    private static OrderDto ToOrder(OrderEntity entity, UserEntity? user) => new()
    {
        Number = entity.Number,
        UserId = entity.UserId,
        CustomerName = user?.FullName ?? string.Empty,
        CustomerPhone = user?.Phone ?? string.Empty,
        CreatedAt = entity.CreatedAt,
        Summary = entity.Summary,
        Note = entity.Note,
        PaymentMethod = (int)entity.PaymentMethod,
        AddressTitle = entity.AddressTitle,
        AddressDetail = entity.AddressDetail,
        CancelReason = entity.CancelReason,
        Subtotal = entity.Subtotal,
        DeliveryFee = entity.DeliveryFee,
        Discount = entity.Discount,
        Total = entity.Total,
        Progress = entity.Progress,
        Status = (int)entity.Status,
        CourierId = entity.CourierId,
        CourierName = entity.CourierName,
        FailReason = entity.FailReason,
        Items = entity.Lines.Select(line => new OrderLineDto
        {
            ProductId = line.ProductId,
            Name = line.Name,
            Quantity = line.Quantity,
            Price = line.Price,
            ImageUrl = line.ImageUrl
        }).ToList()
    };

    private static List<ProductDto> GetFrequentProducts(AppDbContext db, ClaimsPrincipal principal, Dictionary<int, string> names)
    {
        var userId = principal.Identity?.IsAuthenticated == true ? UserId(principal) : 0;
        var ranked = RankOrderedProducts(db, userId > 0 ? userId : null);
        if (ranked.Count == 0 && userId > 0)
            ranked = RankOrderedProducts(db, null);

        if (ranked.Count == 0)
        {
            return db.Products.AsNoTracking()
                .Where(item => item.IsActive && item.Stock > 0 && item.IsFrequent)
                .ToList()
                .Select(item => ToProduct(item, NameOf(names, item.CategoryId)))
                .ToList();
        }

        var ids = ranked.Select(item => item.ProductId).ToList();
        var products = db.Products.AsNoTracking()
            .Where(item => ids.Contains(item.Id) && item.IsActive && item.Stock > 0)
            .ToDictionary(item => item.Id);

        return ranked
            .Where(item => products.ContainsKey(item.ProductId))
            .Select(item => ToProduct(products[item.ProductId], NameOf(names, products[item.ProductId].CategoryId)))
            .ToList();
    }

    private static List<(string ProductId, int Quantity)> RankOrderedProducts(AppDbContext db, int? userId)
    {
        var orders = db.Orders.AsNoTracking()
            .Where(item => item.Status != OrderStatus.Cancelled && item.Status != OrderStatus.DeliveryFailed);
        if (userId is int id)
            orders = orders.Where(item => item.UserId == id);

        return orders
            .SelectMany(item => item.Lines)
            .Where(line => line.ProductId != "")
            .GroupBy(line => line.ProductId)
            .Select(group => new { ProductId = group.Key, Quantity = group.Sum(line => line.Quantity) })
            .OrderByDescending(item => item.Quantity)
            .Take(12)
            .ToList()
            .Select(item => (item.ProductId, item.Quantity))
            .ToList();
    }

    private static void RestoreCart(AppDbContext db, OrderEntity entity)
    {
        foreach (var line in entity.Lines.Where(item => !string.IsNullOrWhiteSpace(item.ProductId) && item.Quantity > 0))
        {
            var existing = db.CartLines.FirstOrDefault(item => item.UserId == entity.UserId && item.ProductId == line.ProductId);
            if (existing is null)
            {
                db.CartLines.Add(new CartLineEntity
                {
                    UserId = entity.UserId,
                    ProductId = line.ProductId,
                    Quantity = line.Quantity
                });
            }
            else
            {
                existing.Quantity += line.Quantity;
            }
        }
    }

    private static bool CanAdminChange(OrderStatus current, OrderStatus next) => next switch
    {
        OrderStatus.Preparing => current is OrderStatus.New,
        OrderStatus.OnTheWay => current is OrderStatus.New or OrderStatus.Preparing or OrderStatus.DeliveryFailed,
        OrderStatus.Delivered => current is OrderStatus.OnTheWay,
        OrderStatus.DeliveryFailed => current is OrderStatus.OnTheWay,
        OrderStatus.Cancelled => current is not OrderStatus.Delivered and not OrderStatus.Cancelled,
        _ => false
    };

    private static bool IsOpen(StoreSettingsEntity settings)
    {
        var open = settings.OpenMinutes;
        var close = settings.CloseMinutes;
        if (open == close)
            return true;
        var now = (int)DateTime.Now.TimeOfDay.TotalMinutes;
        return open < close ? now >= open && now < close : now >= open || now < close;
    }

    private static ProductDto ToProduct(ProductEntity item, string categoryName) => new()
    {
        Id = item.Id,
        CategoryId = item.CategoryId,
        CategoryName = categoryName,
        Name = item.Name,
        Description = item.Description,
        Sku = item.Sku,
        Unit = item.Unit,
        Price = item.Price,
        OriginalPrice = item.OriginalPrice,
        ImageUrl = item.ImageUrl,
        Badge = item.Badge,
        IsDiscountBadge = item.IsDiscountBadge,
        Stock = item.Stock,
        IsActive = item.IsActive,
        ExcludeFromMinCart = item.ExcludeFromMinCart
    };

    private static CategoryDto ToCategory(CategoryEntity item, int count) => new()
    {
        Id = item.Id,
        Name = item.Name,
        ImageUrl = item.ImageUrl,
        IconKey = item.IconKey,
        SortOrder = item.SortOrder,
        IsActive = item.IsActive,
        ProductCount = count
    };

    private static UserDto ToUser(UserEntity user) => new()
    {
        Id = user.Id,
        FullName = user.FullName,
        Phone = user.Phone,
        Email = user.Email,
        IsAdmin = user.IsAdmin,
        IsCourier = user.IsCourier,
        SelectedAddressId = user.SelectedAddressId
    };

    private static Dictionary<int, string> CategoryNames(AppDbContext db) =>
        db.Categories.AsNoTracking().ToDictionary(item => item.Id, item => item.Name);

    private static string NameOf(Dictionary<int, string> names, int? categoryId) =>
        categoryId is int id && names.TryGetValue(id, out var name) ? name : string.Empty;

    private static int UserId(ClaimsPrincipal user) =>
        int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0", CultureInfo.InvariantCulture);

    private static UserEntity? FindUser(AppDbContext db, string username)
    {
        var value = username.Trim();
        if (value.Length == 0)
            return null;

        var lowered = value.ToLowerInvariant();
        var byEmail = db.Users.FirstOrDefault(item => item.Email.ToLower() == lowered);
        if (byEmail is not null)
            return byEmail;

        var digits = NormalizePhone(value);
        if (digits.Length < 10)
            return null;

        var phoneMatch = db.Users
            .AsNoTracking()
            .Select(item => new { item.Id, item.Phone })
            .ToList()
            .FirstOrDefault(item => NormalizePhone(item.Phone) == digits);

        return phoneMatch is null ? null : db.Users.FirstOrDefault(item => item.Id == phoneMatch.Id);
    }

    private static bool TryNormalizeCustomer(
        string fullName, string phone, string email, string password, bool passwordRequired,
        out (string FullName, string Phone, string Email, string Digits, string Password) normalized,
        out string error)
    {
        error = string.Empty;
        normalized = default;
        fullName = fullName.Trim();
        phone = phone.Trim();
        email = email.Trim();
        password = password.Trim();
        if (fullName.Length == 0 || phone.Length == 0 || email.Length == 0 || (passwordRequired && password.Length == 0))
        {
            error = "Lütfen tüm alanları doldurun.";
            return false;
        }
        if (!email.Contains('@') || email.Length < 5)
        {
            error = "Geçerli bir e-posta adresi yazın.";
            return false;
        }
        var digits = NormalizePhone(phone);
        if (digits.Length < 10)
        {
            error = "Geçerli bir telefon numarası yazın.";
            return false;
        }
        if (password.Length > 0 && password.Length < 6)
        {
            error = "Şifre en az 6 karakter olmalı.";
            return false;
        }
        normalized = (fullName, phone, email, digits, password);
        return true;
    }

    private static bool HasDuplicate(AppDbContext db, string email, string digits, int? excludeUserId, out string error)
    {
        error = string.Empty;
        var lowered = email.ToLowerInvariant();
        if (db.Users.Any(item => item.Id != excludeUserId && item.Email.ToLower() == lowered))
        {
            error = "Bu e-posta ile kayıtlı bir hesap var.";
            return true;
        }

        var phones = db.Users
            .AsNoTracking()
            .Where(item => item.Id != excludeUserId)
            .Select(item => item.Phone)
            .ToList();
        if (phones.Any(phone => NormalizePhone(phone) == digits))
        {
            error = "Bu telefon ile kayıtlı bir hesap var.";
            return true;
        }
        return false;
    }

    private static string NormalizePhone(string value)
    {
        var digits = new string(value.Where(char.IsDigit).ToArray());
        if (digits.StartsWith("90") && digits.Length > 10)
            digits = digits[2..];
        if (digits.StartsWith("0") && digits.Length == 11)
            digits = digits[1..];
        return digits;
    }
}
