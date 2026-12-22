using System.Collections.Concurrent;
using Movie.Infrastructure.ExternalSystems.Contracts;

namespace Movie.Tests.Support;

public sealed record UploadedBlob(string Container, string Name, byte[] Content, string ContentType, string Url);

/// <summary>Keeps uploads in memory instead of Azure.</summary>
public sealed class FakeBlobHandler : IBlobHandler
{
    private readonly ConcurrentQueue<UploadedBlob> _uploads = new();
    private readonly ConcurrentQueue<string> _deleted = new();

    public IReadOnlyCollection<UploadedBlob> Uploads => _uploads;
    public IReadOnlyCollection<string> Deleted => _deleted;
    public Exception? UploadError { get; set; }

    public void Reset()
    {
        _uploads.Clear();
        _deleted.Clear();
        UploadError = null;
    }

    public Task<string> UploadAsync(string containerName, string blobName, byte[] content, string contentType)
    {
        if (UploadError != null)
            throw UploadError;

        string url = $"https://blobs.test/{containerName}/{blobName}";
        _uploads.Enqueue(new UploadedBlob(containerName, blobName, content, contentType, url));
        return Task.FromResult(url);
    }

    public async Task<string> UploadAsync(string containerName, string blobName, Stream content, string contentType)
    {
        using MemoryStream copy = new();
        await content.CopyToAsync(copy);
        return await UploadAsync(containerName, blobName, copy.ToArray(), contentType);
    }

    public Task<bool> DeleteAsync(string url, string containerName)
    {
        _deleted.Enqueue(url);
        return Task.FromResult(true);
    }
}
