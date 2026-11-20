using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Options;

namespace RaceDay.Api.Storage;

public sealed class AzureBlobImageStorage(IOptions<AzureStorageOptions> options, ILogger<AzureBlobImageStorage> logger) : IImageStorage
{
    private readonly AzureStorageOptions settings = options.Value;
    private readonly SemaphoreSlim gate = new(1, 1);
    private BlobContainerClient? container;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(settings.ConnectionString);

    public async Task<string> UploadAsync(Stream content, string contentType, string extension, string folder, CancellationToken ct)
    {
        var blob = (await GetContainerAsync(ct)).GetBlobClient($"{folder}/{Guid.NewGuid():N}{extension}");
        await blob.UploadAsync(content, new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = contentType, CacheControl = "public, max-age=31536000" }
        }, ct);
        return blob.Uri.AbsoluteUri;
    }

    public async Task DeleteAsync(string? url, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(url) || !IsConfigured) return;
        try
        {
            var client = await GetContainerAsync(ct);
            var prefix = client.Uri.AbsoluteUri.TrimEnd('/') + "/";
            if (!url.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return;
            await client.DeleteBlobIfExistsAsync(Uri.UnescapeDataString(url[prefix.Length..]), cancellationToken: ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // An orphaned blob is harmless; never fail the user's request because of cleanup.
            logger.LogWarning(ex, "Could not delete blob {Url}", url);
        }
    }

    private async Task<BlobContainerClient> GetContainerAsync(CancellationToken ct)
    {
        if (container is not null) return container;
        await gate.WaitAsync(ct);
        try
        {
            if (container is null)
            {
                var client = new BlobContainerClient(settings.ConnectionString, settings.Container);
                await client.CreateIfNotExistsAsync(PublicAccessType.Blob, cancellationToken: ct);
                container = client;
            }
            return container;
        }
        finally { gate.Release(); }
    }
}
