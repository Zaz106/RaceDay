namespace RaceDay.Api.Storage;

/// <summary>Cloud image storage used only by the API; the MVC application never talks to storage directly.</summary>
public interface IImageStorage
{
    /// <summary>False when no connection string has been supplied, so uploads can fail politely instead of crashing.</summary>
    bool IsConfigured { get; }

    /// <summary>Stores the image under a GUID name inside <paramref name="folder"/> and returns its public URL.</summary>
    Task<string> UploadAsync(Stream content, string contentType, string extension, string folder, CancellationToken ct);

    /// <summary>Best-effort removal of a previously stored image; unknown or foreign URLs are ignored.</summary>
    Task DeleteAsync(string? url, CancellationToken ct);
}

public class AzureStorageOptions
{
    public string? ConnectionString { get; set; }
    public string Container { get; set; } = "raceday-images";
}
