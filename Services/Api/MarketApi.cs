using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace ShoppingMaui.Services.Api;

public class MarketApi
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _http;

    public string LastError { get; private set; } = string.Empty;
    public string? Token { get; set; }

    public MarketApi()
    {
        _http = new HttpClient(new SocketsHttpHandler())
        {
            BaseAddress = new Uri(ResolveBaseUrl()),
            Timeout = TimeSpan.FromSeconds(15)
        };
    }

    public T? Get<T>(string path) => Send<T>(HttpMethod.Get, path);

    public T? Post<T>(string path, object? body = null) => Send<T>(HttpMethod.Post, path, body);

    public T? Put<T>(string path, object? body = null) => Send<T>(HttpMethod.Put, path, body);

    public bool Post(string path, object? body = null) => Send(HttpMethod.Post, path, body);

    public bool Put(string path, object? body = null) => Send(HttpMethod.Put, path, body);

    public bool Delete(string path) => Send(HttpMethod.Delete, path);

    public T? Send<T>(HttpMethod method, string path, object? body = null)
    {
        LastError = string.Empty;
        try
        {
            using var response = SendRaw(method, path, body);
            var text = ReadBody(response);
            if (response.IsSuccessStatusCode)
            {
                if (string.IsNullOrWhiteSpace(text))
                    return default;
                return JsonSerializer.Deserialize<T>(text, Json);
            }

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

    public bool Send(HttpMethod method, string path, object? body = null)
    {
        LastError = string.Empty;
        try
        {
            using var response = SendRaw(method, path, body);
            if (response.IsSuccessStatusCode)
                return true;

            LastError = ReadError(response.StatusCode, ReadBody(response));
            return false;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException or PlatformNotSupportedException)
        {
            LastError = ConnectionError;
            return false;
        }
    }

    private HttpResponseMessage SendRaw(HttpMethod method, string path, object? body)
    {
        using var request = new HttpRequestMessage(method, path);
        if (!string.IsNullOrWhiteSpace(Token))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token);

        if (body is not null)
        {
            var json = JsonSerializer.Serialize(body, Json);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }

        return _http.SendAsync(request).ConfigureAwait(false).GetAwaiter().GetResult();
    }

    private static string ReadBody(HttpResponseMessage response) =>
        response.Content.ReadAsStringAsync().ConfigureAwait(false).GetAwaiter().GetResult();

    private static string ReadError(System.Net.HttpStatusCode status, string text)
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
            System.Net.HttpStatusCode.Unauthorized => "E-posta/telefon veya şifre hatalı.",
            System.Net.HttpStatusCode.Forbidden => "Bu işlem için yetkiniz yok.",
            _ => "İstek tamamlanamadı."
        };
    }

    private static string ResolveBaseUrl()
    {
#if ANDROID
        return "http://10.0.2.2:5127/";
#else
        return "http://localhost:5127/";
#endif
    }

    private const string ConnectionError = "API'ye bağlanılamadı. Önce API'yi çalıştırın (port 5127).";
}
