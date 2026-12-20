using ShoppingMaui.Services.Api;

namespace ShoppingMaui.Helpers;

public static class LocalImagePicker
{
    public static async Task<string?> PickAsync()
    {
        var choice = await Shell.Current.DisplayActionSheet(
            "Görsel",
            "Vazgeç",
            null,
            "Galeriden seç",
            "Fotoğraf çek");

        try
        {
            FileResult? result = choice switch
            {
                "Galeriden seç" => await FilePicker.Default.PickAsync(new PickOptions
                {
                    PickerTitle = "Görsel seçin",
                    FileTypes = FilePickerFileType.Images
                }),
                "Fotoğraf çek" => await CaptureAsync(),
                _ => null
            };

            if (result is null)
                return null;

            var localPath = await SaveAsync(result);
            var api = IPlatformApplication.Current?.Services.GetService<MarketApi>();
            if (api is null)
            {
                await Shell.Current.DisplayAlert("Görsel", "API bağlantısı yok. Görsel yüklenemedi.", "Tamam");
                return null;
            }

            var uploadedUrl = await api.UploadImageAsync(localPath);
            if (!string.IsNullOrWhiteSpace(uploadedUrl))
                return uploadedUrl;

            await Shell.Current.DisplayAlert(
                "Görsel",
                string.IsNullOrWhiteSpace(api.LastError)
                    ? "Görsel sunucuya yüklenemedi. API'nin çalıştığından emin olun."
                    : api.LastError,
                "Tamam");
            return null;
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Görsel", $"Görsel alınamadı: {ex.Message}", "Tamam");
            return null;
        }
    }

    private static async Task<FileResult?> CaptureAsync()
    {
        if (!MediaPicker.Default.IsCaptureSupported)
        {
            await Shell.Current.DisplayAlert("Kamera", "Bu cihazda fotoğraf çekimi desteklenmiyor. Galeriden seçin.", "Tamam");
            return null;
        }

        return await MediaPicker.Default.CapturePhotoAsync();
    }

    private static async Task<string> SaveAsync(FileResult result)
    {
        var folder = Path.Combine(FileSystem.AppDataDirectory, "images");
        Directory.CreateDirectory(folder);

        var extension = Path.GetExtension(result.FileName);
        if (string.IsNullOrWhiteSpace(extension))
            extension = ".jpg";

        var destination = Path.Combine(folder, $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}");
        await using var source = await result.OpenReadAsync();
        await using var target = File.Create(destination);
        await source.CopyToAsync(target);
        return destination;
    }
}
