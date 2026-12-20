using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace ShoppingMaui.Services.Api;

public class MarketApi
{
    private const string BaseUrlKey = "api_base_url";

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    private HttpClient _http;

    public string LastError { get; private set; } = string.Empty;
    public string? Token { get; set; }
    public string BaseUrl { get; private set; }

    public string MediaUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return string.Empty;

        var value = url.Trim();
        if (File.Exists(value))
            return value;

        if (value.StartsWith("//", StringComparison.Ordinal))
            value = "https:" + value;

        if (!value.Contains("://", StringComparison.Ordinal))
        {
            if (value.StartsWith('/'))
                return CombineBase(value);

            if (value.StartsWith("uploads/", StringComparison.OrdinalIgnoreCase))
                return CombineBase("/" + value);

            if (LooksLikeHostPath(value))
                value = "https://" + value;
            else
                return value;
        }

        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return value;
        }

        if (ShouldServeFromApi(uri))
            return RewriteToBase(uri);

        return uri.AbsoluteUri;
    }

    private string CombineBase(string path) =>
        BaseUrl.TrimEnd('/') + (path.StartsWith('/') ? path : "/" + path);

    private string RewriteToBase(Uri uri)
    {
        var current = new Uri(BaseUrl);
        var builder = new UriBuilder(uri)
        {
            Scheme = current.Scheme,
            Host = current.Host,
            Port = current.Port
        };
        return builder.Uri.AbsoluteUri;
    }

    private static bool ShouldServeFromApi(Uri uri) =>
        uri.AbsolutePath.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase)
        || uri.Host is "localhost" or "127.0.0.1" or "10.0.2.2" or "0.0.0.0" or "::1";

    private static bool LooksLikeHostPath(string value)
    {
        if (value.Contains(' ') || value.Contains('\\'))
            return false;

        var slash = value.IndexOf('/');
        var host = slash >= 0 ? value[..slash] : value;
        return host.Contains('.')
            && !host.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)
            && !host.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase)
            && !host.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
            && !host.EndsWith(".webp", StringComparison.OrdinalIgnoreCase);
    }

    public event Action? Unauthorized;

    public MarketApi()
    {
        BaseUrl = ResolveBaseUrl();
        _http = CreateClient(BaseUrl);
    }

    public bool TrySetBaseUrl(string url, out string error)
    {
        error = string.Empty;
        var trimmed = (url ?? string.Empty).Trim();
        if (trimmed.Length == 0)
        {
            Preferences.Default.Remove(BaseUrlKey);
            BaseUrl = DefaultBaseUrl();
            _http = CreateClient(BaseUrl);
            return true;
        }

        if (!trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            && !trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            trimmed = $"http://{trimmed}";
        }

        if (!trimmed.EndsWith('/'))
            trimmed += "/";

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            error = "Geçerli bir sunucu adresi yazın (örn. http://192.168.1.10:5127).";
            return false;
        }

        BaseUrl = uri.AbsoluteUri;
        Preferences.Default.Set(BaseUrlKey, BaseUrl);
        _http = CreateClient(BaseUrl);
        return true;
    }

    public T? Get<T>(string path) => Send<T>(HttpMethod.Get, path);
    public T? Post<T>(string path, object? body = null) => Send<T>(HttpMethod.Post, path, body);
    public T? Put<T>(string path, object? body = null) => Send<T>(HttpMethod.Put, path, body);
    public bool Post(string path, object? body = null) => Send(HttpMethod.Post, path, body);
    public bool Put(string path, object? body = null) => Send(HttpMethod.Put, path, body);
    public bool Delete(string path) => Send(HttpMethod.Delete, path);

    public Task<T?> GetAsync<T>(string path, CancellationToken ct = default) =>
        SendAsync<T>(HttpMethod.Get, path, null, ct);

    public Task<T?> PostAsync<T>(string path, object? body = null, CancellationToken ct = default) =>
        SendAsync<T>(HttpMethod.Post, path, body, ct);

    public Task<T?> PutAsync<T>(string path, object? body = null, CancellationToken ct = default) =>
        SendAsync<T>(HttpMethod.Put, path, body, ct);

    public Task<bool> PostAsync(string path, object? body = null, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, path, body, ct);

    public Task<bool> PutAsync(string path, object? body = null, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Put, path, body, ct);

    public Task<bool> DeleteAsync(string path, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Delete, path, null, ct);

    public async Task<string?> UploadImageAsync(string filePath, CancellationToken ct = default)
    {
        LastError = string.Empty;
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            return null;

        try
        {
            using var form = new MultipartFormDataContent();
            await using var stream = File.OpenRead(filePath);
            using var fileContent = new StreamContent(stream);
            form.Add(fileContent, "file", Path.GetFileName(filePath));

            var hadToken = !string.IsNullOrWhiteSpace(Token);
            using var request = new HttpRequestMessage(HttpMethod.Post, "api/uploads")
            {
                Content = form
            };
            if (hadToken)
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token);

            using var response = await _http.SendAsync(request, ct).ConfigureAwait(false);
            var text = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            if (response.IsSuccessStatusCode)
            {
                var uploaded = JsonSerializer.Deserialize<UploadResponse>(text, Json);
                return uploaded?.Url;
            }

            HandleUnauthorized(response.StatusCode, hadToken);
            LastError = ReadError(response.StatusCode, text);
            return null;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException or PlatformNotSupportedException)
        {
            LastError = ConnectionError;
            return null;
        }
        catch (JsonException)
        {
            LastError = "Sunucu yanıtı okunamadı.";
            return null;
        }
    }

    public T? Send<T>(HttpMethod method, string path, object? body = null) =>
        SendAsync<T>(method, path, body).ConfigureAwait(false).GetAwaiter().GetResult();

    public bool Send(HttpMethod method, string path, object? body = null) =>
        SendAsync(method, path, body).ConfigureAwait(false).GetAwaiter().GetResult();

    public async Task<T?> SendAsync<T>(HttpMethod method, string path, object? body = null, CancellationToken ct = default)
    {
        LastError = string.Empty;
        var hadToken = !string.IsNullOrWhiteSpace(Token);
        try
        {
            using var response = await SendRawAsync(method, path, body, ct).ConfigureAwait(false);
            var text = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            if (response.IsSuccessStatusCode)
            {
                if (string.IsNullOrWhiteSpace(text))
                    return default;
                return JsonSerializer.Deserialize<T>(text, Json);
            }

            HandleUnauthorized(response.StatusCode, hadToken);
            LastError = ReadError(response.StatusCode, text);
            return default;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException or PlatformNotSupportedException)
        {
            LastError = ConnectionError;
            return default;
        }
        catch (JsonException)
        {
            LastError = "Sunucu yanıtı okunamadı.";
            return default;
        }
    }

    public async Task<bool> SendAsync(HttpMethod method, string path, object? body = null, CancellationToken ct = default)
    {
        LastError = string.Empty;
        var hadToken = !string.IsNullOrWhiteSpace(Token);
        try
        {
            using var response = await SendRawAsync(method, path, body, ct).ConfigureAwait(false);
            if (response.IsSuccessStatusCode)
                return true;

            var text = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            HandleUnauthorized(response.StatusCode, hadToken);
            LastError = ReadError(response.StatusCode, text);
            return false;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException or PlatformNotSupportedException)
        {
            LastError = ConnectionError;
            return false;
        }
    }

    private Task<HttpResponseMessage> SendRawAsync(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        var request = new HttpRequestMessage(method, path);
        if (!string.IsNullOrWhiteSpace(Token))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token);

        if (body is not null)
        {
            var json = JsonSerializer.Serialize(body, Json);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }

        return _http.SendAsync(request, ct);
    }

    private void HandleUnauthorized(HttpStatusCode status, bool hadToken)
    {
        if (status == HttpStatusCode.Unauthorized && hadToken)
            Unauthorized?.Invoke();
    }

    private static string ReadError(HttpStatusCode status, string text)
    {
        if (!string.IsNullOrWhiteSpace(text))
        {
            try
            {
                var error = JsonSerializer.Deserialize<ErrorDto>(text, Json);
                if (!string.IsNullOrWhiteSpace(error?.Message))
                    return error.Message;
            }
            catch (JsonException)
            {
            }
        }

        return status switch
        {
            HttpStatusCode.Unauthorized => "E-posta/telefon veya şifre hatalı.",
            HttpStatusCode.Forbidden => "Bu işlem için yetkiniz yok.",
            _ => "İstek tamamlanamadı."
        };
    }

    private static HttpClient CreateClient(string baseUrl) => new(new SocketsHttpHandler())
    {
        BaseAddress = new Uri(baseUrl),
        Timeout = TimeSpan.FromSeconds(15)
    };

    private static string ResolveBaseUrl()
    {
        var saved = Preferences.Default.Get(BaseUrlKey, string.Empty);
        if (!string.IsNullOrWhiteSpace(saved) && Uri.TryCreate(saved, UriKind.Absolute, out var uri))
            return uri.AbsoluteUri;

        return DefaultBaseUrl();
    }

    private static string DefaultBaseUrl()
    {
#if ANDROID
        return "http://10.0.2.2:5127/";
#else
        return "http://localhost:5127/";
#endif
    }

    private const string ConnectionError = "API'ye bağlanılamadı. Önce API'yi çalıştırın (port 5127).";
}
