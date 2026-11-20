using RaceDay.Api.Storage;

namespace RaceDay.Tests;

/// <summary>In-memory stand-in for Azure Blob Storage so tests never need cloud credentials.</summary>
public class FakeImageStorage : IImageStorage
{
    public bool IsConfigured { get; set; } = true;
    public List<string> Stored { get; } = [];
    public List<string> Deleted { get; } = [];

    public Task<string> UploadAsync(Stream content, string contentType, string extension, string folder, CancellationToken ct)
    {
        var url = $"https://fake.blob.local/raceday-images/{folder}/{Guid.NewGuid():N}{extension}";
        Stored.Add(url);
        return Task.FromResult(url);
    }

    public Task DeleteAsync(string? url, CancellationToken ct)
    {
        if (url is not null) Deleted.Add(url);
        return Task.CompletedTask;
    }
}
