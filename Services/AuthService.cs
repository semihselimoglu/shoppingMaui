using CommunityToolkit.Mvvm.ComponentModel;
using ShoppingMaui.Models;
using ShoppingMaui.Services.Api;

namespace ShoppingMaui.Services;

public partial class AuthService : ObservableObject
{
    private const string RememberKey = "auth_remember";
    private const string TokenKey = "auth_token";

    private readonly MarketApi _api;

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

    [ObservableProperty]
    public partial bool IsCourier { get; set; }

    public int? SelectedAddressId { get; private set; }
    public string LastError { get; private set; } = string.Empty;
    public string LoggedInRoute => IsAdmin ? "//admin-dashboard" : IsCourier ? "//courier" : "//home";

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

    public AuthService(MarketApi api)
    {
        _api = api;
        _api.Unauthorized += OnApiUnauthorized;
    }

    private void OnApiUnauthorized()
    {
        if (!IsLoggedIn)
            return;

        MainThread.BeginInvokeOnMainThread(async () =>
        {
            if (!IsLoggedIn)
                return;

            Logout();
            if (Shell.Current is not null)
                await Shell.Current.GoToAsync("//login");
        });
    }

    public void Restore()
    {
        if (!Preferences.Default.Get(RememberKey, false))
            return;

        var token = Preferences.Default.Get(TokenKey, string.Empty);
        if (string.IsNullOrWhiteSpace(token))
            return;

        _api.Token = token;
        var user = _api.Get<UserDto>("api/auth/me");
        if (user is null)
        {
            ClearSession();
            return;
        }

        Apply(user);
    }

    public bool TryLogin(string username, string password, bool remember)
    {
        LastError = string.Empty;
        var result = _api.Post<AuthResponse>("api/auth/login", new AuthRequest
        {
            Username = username.Trim(),
            Password = password,
            Remember = remember
        });
        if (result is null)
        {
            LastError = string.IsNullOrWhiteSpace(_api.LastError)
                ? "E-posta/telefon veya şifre hatalı."
                : _api.LastError;
            return false;
        }

        StoreSession(result.Token, remember);
        Apply(result.User);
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

        var result = _api.Post<AuthResponse>("api/auth/register", new RegisterRequest
        {
            FullName = fullName,
            Phone = phone,
            Email = email,
            Password = password
        });
        if (result is null)
        {
            error = string.IsNullOrWhiteSpace(_api.LastError)
                ? "Kayıt tamamlanamadı."
                : _api.LastError;
            return false;
        }

        StoreSession(result.Token, remember: true);
        Apply(result.User);
        return true;
    }

    public bool TryUpdateProfile(string fullName, string phone, out string error)
    {
        error = string.Empty;
        if (UserId is null)
        {
            error = "Giriş yapılmamış.";
            return false;
        }

        fullName = fullName.Trim();
        phone = phone.Trim();
        if (fullName.Length == 0 || phone.Length == 0)
        {
            error = "Ad ve telefon boş bırakılamaz.";
            return false;
        }

        if (NormalizePhone(phone).Length < 10)
        {
            error = "Geçerli bir telefon numarası yazın.";
            return false;
        }

        var user = _api.Put<UserDto>("api/auth/profile", new ProfileRequest
        {
            FullName = fullName,
            Phone = phone
        });
        if (user is null)
        {
            error = string.IsNullOrWhiteSpace(_api.LastError) ? "Profil güncellenemedi." : _api.LastError;
            return false;
        }

        Apply(user);
        return true;
    }

    public bool TryChangePassword(string currentPassword, string newPassword, out string error)
    {
        error = string.Empty;
        if (UserId is null)
        {
            error = "Giriş yapılmamış.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(currentPassword) || string.IsNullOrWhiteSpace(newPassword))
        {
            error = "Mevcut ve yeni şifreyi yazın.";
            return false;
        }

        if (newPassword.Trim().Length < 6)
        {
            error = "Yeni şifre en az 6 karakter olmalı.";
            return false;
        }

        if (!_api.Put("api/auth/password", new ChangePasswordRequest
            {
                CurrentPassword = currentPassword,
                NewPassword = newPassword
            }))
        {
            error = string.IsNullOrWhiteSpace(_api.LastError) ? "Şifre değiştirilemedi." : _api.LastError;
            return false;
        }

        return true;
    }

    public void Logout()
    {
        ClearSession();
        IsLoggedIn = false;
        FullName = string.Empty;
        Phone = string.Empty;
        Email = string.Empty;
        IsAdmin = false;
        IsCourier = false;
        SelectedAddressId = null;
        UserId = null;
        OnPropertyChanged(nameof(Initials));
    }

    public void SetSelectedAddressId(int? addressId)
    {
        SelectedAddressId = addressId;
        if (addressId is int id)
            _api.Put($"api/auth/address/{id}");
    }

    public IReadOnlyList<Courier> GetCouriers() =>
        _api.Get<List<CourierDto>>("api/couriers")
            ?.Select(item => new Courier
            {
                Id = item.Id,
                FullName = item.FullName,
                Phone = item.Phone,
                Email = item.Email
            })
            .ToList()
        ?? [];

    public bool TryCreateCourier(string fullName, string phone, string email, string password, out string error)
    {
        if (!TryNormalizeCourier(fullName, phone, email, password, passwordRequired: true, out var normalized, out error))
            return false;

        if (!_api.Post("api/couriers", new CourierRequest
            {
                FullName = normalized.FullName,
                Phone = normalized.Phone,
                Email = normalized.Email,
                Password = normalized.Password
            }))
        {
            error = string.IsNullOrWhiteSpace(_api.LastError) ? "Kurye eklenemedi." : _api.LastError;
            return false;
        }

        return true;
    }

    public bool TryUpdateCourier(int id, string fullName, string phone, string email, string password, out string error)
    {
        if (!TryNormalizeCourier(fullName, phone, email, password, passwordRequired: false, out var normalized, out error))
            return false;

        if (!_api.Put($"api/couriers/{id}", new CourierRequest
            {
                FullName = normalized.FullName,
                Phone = normalized.Phone,
                Email = normalized.Email,
                Password = normalized.Password
            }))
        {
            error = string.IsNullOrWhiteSpace(_api.LastError) ? "Kurye güncellenemedi." : _api.LastError;
            return false;
        }

        return true;
    }

    public bool TryDeleteCourier(int id, out string error)
    {
        error = string.Empty;
        if (_api.Delete($"api/couriers/{id}"))
            return true;

        error = string.IsNullOrWhiteSpace(_api.LastError)
            ? "Kurye silinemedi."
            : _api.LastError;
        return false;
    }

    private void StoreSession(string token, bool remember)
    {
        _api.Token = token;
        if (remember)
        {
            Preferences.Default.Set(RememberKey, true);
            Preferences.Default.Set(TokenKey, token);
        }
        else
        {
            Preferences.Default.Remove(RememberKey);
            Preferences.Default.Remove(TokenKey);
        }
    }

    private void ClearSession()
    {
        _api.Token = null;
        Preferences.Default.Remove(RememberKey);
        Preferences.Default.Remove(TokenKey);
        Preferences.Default.Remove("auth_user_id");
    }

    private void Apply(UserDto user)
    {
        FullName = user.FullName;
        Phone = user.Phone;
        Email = user.Email;
        IsAdmin = user.IsAdmin;
        IsCourier = user.IsCourier;
        SelectedAddressId = user.SelectedAddressId;
        IsLoggedIn = true;
        UserId = user.Id;
        OnPropertyChanged(nameof(Initials));
    }

    private static bool TryNormalizeCourier(
        string fullName,
        string phone,
        string email,
        string password,
        bool passwordRequired,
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
