using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.EntityFrameworkCore;
using ShoppingMaui.Data;

namespace ShoppingMaui.Services;

public partial class AuthService : ObservableObject
{
    private const string RememberKey = "auth_remember";
    private const string UserIdKey = "auth_user_id";

    private readonly IDbContextFactory<AppDbContext> _dbFactory;

    [ObservableProperty]
    public partial bool IsLoggedIn { get; set; }

    [ObservableProperty]
    public partial int? UserId { get; set; }

    [ObservableProperty]
    public partial string FullName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Phone { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Email { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsAdmin { get; set; }

    public string LoggedInRoute => IsAdmin ? "//admin-orders" : "//home";

    public string Initials
    {
        get
        {
            var parts = FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
                return "?";
            if (parts.Length == 1)
                return parts[0][..1].ToUpperInvariant();
            return $"{parts[0][0]}{parts[^1][0]}".ToUpperInvariant();
        }
    }

    public AuthService(IDbContextFactory<AppDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
        using var db = _dbFactory.CreateDbContext();
        DbInitializer.EnsureCreated(db);
    }

    public void Restore()
    {
        if (!Preferences.Default.Get(RememberKey, false))
            return;

        var savedId = Preferences.Default.Get(UserIdKey, 0);
        if (savedId <= 0)
            return;

        using var db = _dbFactory.CreateDbContext();
        var user = db.Users.AsNoTracking().FirstOrDefault(item => item.Id == savedId);
        if (user is null)
        {
            Preferences.Default.Remove(RememberKey);
            Preferences.Default.Remove(UserIdKey);
            return;
        }

        Apply(user);
    }

    public bool TryLogin(string username, string password, bool remember)
    {
        using var db = _dbFactory.CreateDbContext();
        var user = FindUser(db, username);
        if (user is null || user.Password != password)
            return false;

        if (remember)
        {
            Preferences.Default.Set(RememberKey, true);
            Preferences.Default.Set(UserIdKey, user.Id);
        }
        else
        {
            Preferences.Default.Remove(RememberKey);
            Preferences.Default.Remove(UserIdKey);
        }

        Apply(user);
        return true;
    }

    public bool TryRegister(string fullName, string phone, string email, string password, out string error)
    {
        error = string.Empty;
        fullName = fullName.Trim();
        phone = phone.Trim();
        email = email.Trim();

        if (fullName.Length == 0 || phone.Length == 0 || email.Length == 0 || password.Length == 0)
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

        if (password.Length < 6)
        {
            error = "Şifre en az 6 karakter olmalı.";
            return false;
        }

        using var db = _dbFactory.CreateDbContext();
        var users = db.Users.ToList();
        if (users.Any(item => item.Email.Equals(email, StringComparison.OrdinalIgnoreCase)))
        {
            error = "Bu e-posta ile kayıtlı bir hesap var.";
            return false;
        }

        if (users.Any(item => NormalizePhone(item.Phone) == digits))
        {
            error = "Bu telefon ile kayıtlı bir hesap var.";
            return false;
        }

        var user = new UserEntity
        {
            FullName = fullName,
            Phone = phone,
            Email = email,
            Password = password,
            IsAdmin = false
        };

        db.Users.Add(user);
        db.SaveChanges();
        Apply(user);
        return true;
    }

    public void Logout()
    {
        IsLoggedIn = false;
        FullName = string.Empty;
        Phone = string.Empty;
        Email = string.Empty;
        IsAdmin = false;
        UserId = null;
        Preferences.Default.Remove(RememberKey);
        Preferences.Default.Remove(UserIdKey);
        OnPropertyChanged(nameof(Initials));
    }

    public void SetSelectedAddressId(int? addressId)
    {
        if (UserId is not int userId)
            return;

        using var db = _dbFactory.CreateDbContext();
        var user = db.Users.FirstOrDefault(item => item.Id == userId);
        if (user is null)
            return;

        user.SelectedAddressId = addressId;
        db.SaveChanges();
    }

    private void Apply(UserEntity user)
    {
        FullName = user.FullName;
        Phone = user.Phone;
        Email = user.Email;
        IsAdmin = user.IsAdmin;
        IsLoggedIn = true;
        UserId = user.Id;
        OnPropertyChanged(nameof(Initials));
    }

    private static UserEntity? FindUser(AppDbContext db, string username)
    {
        var value = username.Trim();
        if (value.Length == 0)
            return null;

        var users = db.Users.AsNoTracking().ToList();
        var emailMatch = users.FirstOrDefault(item =>
            item.Email.Equals(value, StringComparison.OrdinalIgnoreCase));
        if (emailMatch is not null)
            return emailMatch;

        var digits = NormalizePhone(value);
        return users.FirstOrDefault(item => NormalizePhone(item.Phone) == digits);
    }

    public static string NormalizePhone(string value)
    {
        var digits = new string(value.Where(char.IsDigit).ToArray());
        if (digits.StartsWith("90") && digits.Length > 10)
            digits = digits[2..];
        if (digits.StartsWith("0") && digits.Length == 11)
            digits = digits[1..];
        return digits;
    }
}
