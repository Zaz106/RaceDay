using Microsoft.AspNetCore.Mvc;

namespace RaceDay.Api.Storage;

/// <summary>Validates an uploaded image (type, size and real file signature) and stores it through <see cref="IImageStorage"/>.</summary>
public static class ImageUploads
{
    public const long MaxBytes = 5 * 1024 * 1024;

    public static async Task<(string? Url, ObjectResult? Error)> StoreAsync(
        ControllerBase controller, IImageStorage storage, IFormFile? file, string folder, CancellationToken ct)
    {
        if (file is null || file.Length == 0) return (null, Fail(controller, 400, "Choose an image file to upload."));
        if (file.Length > MaxBytes) return (null, Fail(controller, 400, "The image must be 5 MB or smaller."));

        await using var stream = file.OpenReadStream();
        var header = new byte[12];
        var read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, ct);
        var kind = Detect(header.AsSpan(0, read));
        if (kind is null) return (null, Fail(controller, 400, "Only JPG, PNG or WEBP images are accepted."));
        stream.Position = 0;

        if (!storage.IsConfigured) return (null, Fail(controller, 503, "Image storage is not configured on the server."));
        try
        {
            return (await storage.UploadAsync(stream, kind.Value.ContentType, kind.Value.Extension, folder, ct), null);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            var logger = controller.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("ImageUploads");
            logger.LogError(ex, "Image upload failed");
            return (null, Fail(controller, 503, "Image storage is currently unavailable. Please try again later."));
        }
    }

    private static (string ContentType, string Extension)? Detect(ReadOnlySpan<byte> h)
    {
        if (h.Length >= 3 && h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF) return ("image/jpeg", ".jpg");
        if (h.Length >= 8 && h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47) return ("image/png", ".png");
        if (h.Length >= 12 && h[..4].SequenceEqual("RIFF"u8) && h.Slice(8, 4).SequenceEqual("WEBP"u8)) return ("image/webp", ".webp");
        return null;
    }

    private static ObjectResult Fail(ControllerBase c, int status, string detail) => c.Problem(statusCode: status, detail: detail);
}
