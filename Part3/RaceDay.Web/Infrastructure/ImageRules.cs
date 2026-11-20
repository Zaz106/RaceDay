namespace RaceDay.Web.Infrastructure;

/// <summary>Quick checks on an upload before it is forwarded. The API re-validates the real file contents.</summary>
public static class ImageRules
{
    public const long MaxBytes = 5 * 1024 * 1024;
    private static readonly string[] Extensions = [".jpg", ".jpeg", ".png", ".webp"];

    /// <summary>Returns a user-facing problem, or null when the file looks acceptable. A missing file is allowed only if <paramref name="required"/> is false.</summary>
    public static string? Check(IFormFile? file, bool required = true)
    {
        if (file is null || file.Length == 0) return required ? "Choose an image to upload." : null;
        if (!Extensions.Contains(Path.GetExtension(file.FileName).ToLowerInvariant())) return "Choose a JPG, PNG or WEBP image.";
        if (file.Length > MaxBytes) return "The image must be 5 MB or smaller.";
        return null;
    }
}
