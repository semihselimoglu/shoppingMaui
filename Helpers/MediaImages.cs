using ShoppingMaui.Services.Api;

namespace ShoppingMaui.Helpers;

public static class MediaImages
{
    public static ImageSource? From(string? url)
    {
        var api = IPlatformApplication.Current?.Services.GetService<MarketApi>();
        var resolved = api?.MediaUrl(url) ?? url?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(resolved))
            return null;

        if (Uri.TryCreate(resolved, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            return new UriImageSource
            {
                Uri = uri,
                CachingEnabled = true,
                CacheValidity = TimeSpan.FromMinutes(10)
            };
        }

        if (File.Exists(resolved))
            return ImageSource.FromFile(resolved);

        return resolved;
    }

    public static async Task<ImageSource?> LoadAsync(string? url)
    {
        var api = IPlatformApplication.Current?.Services.GetService<MarketApi>();
        var resolved = api?.MediaUrl(url) ?? url?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(resolved))
            return null;

        if (Uri.TryCreate(resolved, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            try
            {
                using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
                var bytes = await client.GetByteArrayAsync(uri).ConfigureAwait(false);
                if (bytes.Length == 0)
                    return null;

                return ImageSource.FromStream(() => new MemoryStream(bytes));
            }
            catch
            {
                return From(resolved);
            }
        }

        return From(resolved);
    }
}
