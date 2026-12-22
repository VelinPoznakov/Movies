namespace Movie.Infrastructure.ExternalSystems.Contracts;

public interface IBlobHandler
{
    Task<string> UploadAsync(string containerName, string blobName, byte[] content, string contentType);
    Task<string> UploadAsync(string containerName, string blobName, Stream content, string contentType);
    Task<bool> DeleteAsync(string url, string containerName);
}